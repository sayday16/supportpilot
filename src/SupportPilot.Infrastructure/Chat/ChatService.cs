using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.ML.Tokenizers;
using SupportPilot.Domain.Conversations;
using SupportPilot.Infrastructure.Limits;
using SupportPilot.Infrastructure.Persistence;
using SupportPilot.Infrastructure.Search;
using SupportPilot.Infrastructure.Security;
using SupportPilot.Infrastructure.Tenancy;
using SupportPilot.Infrastructure.Tools;

namespace SupportPilot.Infrastructure.Chat;

public sealed partial class ChatService(
    SupportPilotDbContext dbContext,
    ICurrentTenant currentTenant,
    ChunkSearchService searchService,
    ChatToolFactory toolFactory,
    TokenBudgetService tokenBudget,
    IChatClient chatClient,
    Tokenizer tokenizer,
    TimeProvider timeProvider,
    IOptions<ChatSettings> settings,
    ILogger<ChatService> logger)
{
    public const string FailureMessage = "The assistant is temporarily unavailable. Please try again later.";
    public const string RefusalMessage = "Sorry, I can only answer questions about our products and services.";
    public const string LeakMessage = "Sorry, I can't share that. Please ask a question about our products and services.";

    public Task<ChatStart> StartAsync(Guid? conversationId, string question, CancellationToken cancellationToken) =>
        StartAsync(conversationId, question, null, cancellationToken);

    public async Task<ChatStart> StartAsync(Guid? conversationId, string question, ChatVisitor? visitor, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(question);

        var tenantId = currentTenant.TenantId ?? throw new InvalidOperationException("Current tenant is not set.");
        var now = timeProvider.GetUtcNow();

        var budget = await tokenBudget.GetAsync(tenantId, cancellationToken);
        if (budget.IsExhausted)
        {
            LogLimitReached(logger, tenantId, budget.Used, budget.Limit);
            return ChatStart.LimitReached;
        }

        Conversation? conversation;
        List<Message> history;

        if (conversationId is null)
        {
            conversation = new Conversation(tenantId, question, now, visitor?.SiteKeyId, visitor?.VisitorId);
            dbContext.Conversations.Add(conversation);
            history = [];
        }
        else
        {
            var siteKeyId = visitor?.SiteKeyId;
            var visitorId = visitor?.VisitorId;
            conversation = await dbContext.Conversations.FirstOrDefaultAsync(
                c => c.Id == conversationId && c.SiteKeyId == siteKeyId && c.VisitorId == visitorId,
                cancellationToken);
            if (conversation is null)
            {
                return ChatStart.NotFound;
            }

            history = await dbContext.Messages
                .Where(m => m.ConversationId == conversation.Id)
                .OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id)
                .Take(settings.Value.MaxHistoryMessages)
                .ToListAsync(cancellationToken);
            history.Reverse();
            conversation.Touch(now);
        }

        var businessName = await dbContext.Tenants
            .Where(t => t.Id == tenantId)
            .Select(t => t.Name)
            .SingleAsync(cancellationToken);
        var turn = await PrepareAsync(conversation, businessName, history, question, cancellationToken);

        dbContext.Messages.Add(Message.FromUser(conversation, question, now));
        await dbContext.SaveChangesAsync(cancellationToken);

        return ChatStart.Started(turn);
    }

    private async Task<ChatTurn> PrepareAsync(
        Conversation conversation,
        string businessName,
        List<Message> history,
        string question,
        CancellationToken cancellationToken)
    {
        if (PromptInjectionDetector.IsSuspicious(question))
        {
            LogInjection(logger, conversation.Id);
            return new ChatTurn(conversation, ChatPrompt.Empty, [], ChatTurnMode.Refuse);
        }

        IReadOnlyList<ChunkSearchResult> chunks;
        try
        {
            chunks = await searchService.SearchAsync(question, null, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogSearchFailed(logger, exception, conversation.Id);
            return new ChatTurn(conversation, ChatPrompt.Empty, [], ChatTurnMode.Unavailable);
        }

        var tools = await toolFactory.CreateAsync(conversation.Id, cancellationToken);
        var prompt = ChatPrompt.Build(businessName, history, question, chunks, tokenizer, settings.Value, tools.Count > 0);
        return new ChatTurn(conversation, prompt, tools);
    }

    public async IAsyncEnumerable<ChatStreamEvent> StreamAsync(
        ChatTurn turn,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(turn);

        yield return new ConversationStarted(turn.Conversation.Id);
        yield return new SourcesFound(turn.Prompt.Sources);

        if (turn.Mode == ChatTurnMode.Unavailable)
        {
            yield return new AnswerFailed(FailureMessage);
            yield break;
        }

        if (turn.Mode == ChatTurnMode.Refuse)
        {
            yield return new AnswerDelta(RefusalMessage);
            yield return await SaveAnswerAsync(turn, RefusalMessage, 0, 0, cancellationToken);
            yield break;
        }

        var options = new ChatOptions
        {
            Temperature = settings.Value.Temperature,
            MaxOutputTokens = settings.Value.MaxOutputTokens,
            Tools = turn.Tools.Count > 0 ? [.. turn.Tools] : null,
        };

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(settings.Value.ResponseTimeoutSeconds));

        var guard = new PromptLeakGuard(turn.Prompt.LeakMarkers);
        UsageDetails? usage = null;
        var failed = false;

        var updates = chatClient.GetStreamingResponseAsync(turn.Prompt.Messages, options, timeout.Token);
        await using (var enumerator = updates.GetAsyncEnumerator(timeout.Token))
        {
            while (true)
            {
                ChatResponseUpdate update;
                try
                {
                    if (!await enumerator.MoveNextAsync())
                    {
                        break;
                    }

                    update = enumerator.Current;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    LogCancelled(logger, turn.Conversation.Id);
                    throw;
                }
                catch (OperationCanceledException) when (timeout.IsCancellationRequested)
                {
                    LogTimedOut(logger, turn.Conversation.Id, settings.Value.ResponseTimeoutSeconds);
                    failed = true;
                    break;
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    LogFailed(logger, exception, turn.Conversation.Id);
                    failed = true;
                    break;
                }

                foreach (var content in update.Contents.OfType<UsageContent>())
                {
                    usage ??= new UsageDetails();
                    usage.Add(content.Details);
                }

                foreach (var call in update.Contents.OfType<FunctionCallContent>())
                {
                    yield return new ToolCalled(call.Name);
                }

                if (!string.IsNullOrEmpty(update.Text))
                {
                    var ready = guard.Append(update.Text);
                    if (guard.LeakDetected)
                    {
                        break;
                    }

                    if (ready.Length > 0)
                    {
                        yield return new AnswerDelta(ready);
                    }
                }
            }
        }

        if (guard.LeakDetected)
        {
            LogLeakBlocked(logger, turn.Conversation.Id);
            yield return new AnswerFailed(LeakMessage);
            yield break;
        }

        var rest = guard.Flush();
        if (rest.Length > 0)
        {
            yield return new AnswerDelta(rest);
        }

        if (failed || guard.Text.Length == 0)
        {
            yield return new AnswerFailed(FailureMessage);
            yield break;
        }

        var text = guard.Text;
        var inputTokens = (int)(usage?.InputTokenCount ?? turn.Prompt.Messages.Sum(m => tokenizer.CountTokens(m.Text)));
        var outputTokens = (int)(usage?.OutputTokenCount ?? tokenizer.CountTokens(text));

        yield return await SaveAnswerAsync(turn, text, inputTokens, outputTokens, cancellationToken);
    }

    private async Task<AnswerCompleted> SaveAnswerAsync(ChatTurn turn, string text, int inputTokens, int outputTokens, CancellationToken cancellationToken)
    {
        var message = Message.FromAssistant(
            turn.Conversation,
            text,
            turn.Prompt.Sources,
            inputTokens,
            outputTokens,
            timeProvider.GetUtcNow());
        dbContext.Messages.Add(message);
        turn.Conversation.AddUsage(inputTokens, outputTokens);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new AnswerCompleted(message.Id, inputTokens, outputTokens);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Chat answer in conversation {ConversationId} was cancelled by the client")]
    private static partial void LogCancelled(ILogger logger, Guid conversationId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Chat provider failed in conversation {ConversationId}")]
    private static partial void LogFailed(ILogger logger, Exception exception, Guid conversationId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Chat provider did not finish in {TimeoutSeconds} s in conversation {ConversationId}")]
    private static partial void LogTimedOut(ILogger logger, Guid conversationId, int timeoutSeconds);

    [LoggerMessage(Level = LogLevel.Error, Message = "Knowledge search failed in conversation {ConversationId}")]
    private static partial void LogSearchFailed(ILogger logger, Exception exception, Guid conversationId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Possible prompt injection refused in conversation {ConversationId}")]
    private static partial void LogInjection(ILogger logger, Guid conversationId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Answer blocked because it exposed the system prompt in conversation {ConversationId}")]
    private static partial void LogLeakBlocked(ILogger logger, Guid conversationId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Monthly token limit reached for tenant {TenantId}: {Used} of {Limit}")]
    private static partial void LogLimitReached(ILogger logger, Guid tenantId, long used, long limit);
}
