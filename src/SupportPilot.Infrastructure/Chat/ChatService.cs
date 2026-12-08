using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.ML.Tokenizers;
using SupportPilot.Domain.Conversations;
using SupportPilot.Infrastructure.Persistence;
using SupportPilot.Infrastructure.Search;
using SupportPilot.Infrastructure.Tenancy;
using SupportPilot.Infrastructure.Tools;

namespace SupportPilot.Infrastructure.Chat;

public sealed partial class ChatService(
    SupportPilotDbContext dbContext,
    ICurrentTenant currentTenant,
    ChunkSearchService searchService,
    ChatToolFactory toolFactory,
    IChatClient chatClient,
    Tokenizer tokenizer,
    TimeProvider timeProvider,
    IOptions<ChatSettings> settings,
    ILogger<ChatService> logger)
{
    public const string FailureMessage = "The assistant is temporarily unavailable. Please try again later.";

    public Task<ChatTurn?> StartAsync(Guid? conversationId, string question, CancellationToken cancellationToken) =>
        StartAsync(conversationId, question, null, cancellationToken);

    public async Task<ChatTurn?> StartAsync(Guid? conversationId, string question, ChatVisitor? visitor, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(question);

        var tenantId = currentTenant.TenantId ?? throw new InvalidOperationException("Current tenant is not set.");
        var now = timeProvider.GetUtcNow();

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
                return null;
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
        var chunks = await searchService.SearchAsync(question, null, cancellationToken);
        var tools = await toolFactory.CreateAsync(conversation.Id, cancellationToken);
        var prompt = ChatPrompt.Build(businessName, history, question, chunks, tokenizer, settings.Value, tools.Count > 0);

        dbContext.Messages.Add(Message.FromUser(conversation, question, now));
        await dbContext.SaveChangesAsync(cancellationToken);

        return new ChatTurn(conversation, prompt, tools);
    }

    public async IAsyncEnumerable<ChatStreamEvent> StreamAsync(
        ChatTurn turn,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(turn);

        yield return new ConversationStarted(turn.Conversation.Id);
        yield return new SourcesFound(turn.Prompt.Sources);

        var options = new ChatOptions
        {
            Temperature = settings.Value.Temperature,
            MaxOutputTokens = settings.Value.MaxOutputTokens,
            Tools = turn.Tools.Count > 0 ? [.. turn.Tools] : null,
        };

        var answer = new StringBuilder();
        UsageDetails? usage = null;
        var failed = false;

        var updates = chatClient.GetStreamingResponseAsync(turn.Prompt.Messages, options, cancellationToken);
        await using (var enumerator = updates.GetAsyncEnumerator(cancellationToken))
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
                    answer.Append(update.Text);
                    yield return new AnswerDelta(update.Text);
                }
            }
        }

        if (failed || answer.Length == 0)
        {
            yield return new AnswerFailed(FailureMessage);
            yield break;
        }

        var text = answer.ToString();
        var inputTokens = (int)(usage?.InputTokenCount ?? turn.Prompt.Messages.Sum(m => tokenizer.CountTokens(m.Text)));
        var outputTokens = (int)(usage?.OutputTokenCount ?? tokenizer.CountTokens(text));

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

        yield return new AnswerCompleted(message.Id, inputTokens, outputTokens);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Chat answer in conversation {ConversationId} was cancelled by the client")]
    private static partial void LogCancelled(ILogger logger, Guid conversationId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Chat provider failed in conversation {ConversationId}")]
    private static partial void LogFailed(ILogger logger, Exception exception, Guid conversationId);
}
