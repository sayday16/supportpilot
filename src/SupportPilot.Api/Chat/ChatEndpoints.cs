using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using SupportPilot.Api.RateLimiting;
using SupportPilot.Api.Tools;
using SupportPilot.Infrastructure.Chat;

namespace SupportPilot.Api.Chat;

public static class ChatEndpoints
{
    public const string TokenLimitTitle = "The assistant has reached its monthly limit. Please contact the business directly.";

    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/chat", ChatAsync)
            .WithTags("Chat")
            .RequireAuthorization()
            .RequireRateLimiting(RateLimitPolicies.Chat)
            .Produces(StatusCodes.Status200OK, contentType: "text/event-stream")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        var conversations = app.MapGroup("/api/conversations")
            .WithTags("Chat")
            .RequireAuthorization();

        conversations.MapGet("/", ListAsync)
            .Produces<IReadOnlyList<ConversationResponse>>();

        conversations.MapGet("/{id:guid}/messages", GetMessagesAsync)
            .Produces<IReadOnlyList<MessageResponse>>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        conversations.MapGet("/{id:guid}/tool-calls", GetToolCallsAsync)
            .Produces<IReadOnlyList<ToolCallResponse>>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<IResult> ChatAsync(
        ChatRequest request,
        ChatService chatService,
        CancellationToken cancellationToken)
    {
        var start = await chatService.StartAsync(request.ConversationId, request.Message, cancellationToken);
        return ToResult(start, chatService, cancellationToken);
    }

    internal static IResult ToResult(ChatStart start, ChatService chatService, CancellationToken cancellationToken) => start.Status switch
    {
        ChatStartStatus.Started => TypedResults.ServerSentEvents(ToSse(chatService.StreamAsync(start.Turn!, cancellationToken), cancellationToken)),
        ChatStartStatus.ConversationNotFound => NotFound(),
        ChatStartStatus.TokenLimitReached => Results.Problem(
            statusCode: StatusCodes.Status429TooManyRequests,
            title: TokenLimitTitle),
        _ => throw new InvalidOperationException($"Unknown chat start status {start.Status}."),
    };

    private static async Task<IReadOnlyList<ConversationResponse>> ListAsync(
        ConversationService conversationService,
        CancellationToken cancellationToken)
    {
        var conversations = await conversationService.ListAsync(cancellationToken);
        return [.. conversations.Select(ConversationResponse.From)];
    }

    private static async Task<IResult> GetMessagesAsync(
        Guid id,
        ConversationService conversationService,
        CancellationToken cancellationToken)
    {
        var messages = await conversationService.GetMessagesAsync(id, cancellationToken);
        return messages is null ? NotFound() : Results.Ok(messages.Select(MessageResponse.From).ToList());
    }

    private static async Task<IResult> GetToolCallsAsync(
        Guid id,
        ConversationService conversationService,
        CancellationToken cancellationToken)
    {
        var calls = await conversationService.GetToolCallsAsync(id, cancellationToken);
        return calls is null ? NotFound() : Results.Ok(calls.Select(ToolCallResponse.From).ToList());
    }

    internal static async IAsyncEnumerable<SseItem<object>> ToSse(
        IAsyncEnumerable<ChatStreamEvent> events,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var chatEvent in events.WithCancellation(cancellationToken))
        {
            yield return chatEvent switch
            {
                ConversationStarted started => new SseItem<object>(started, "conversation"),
                SourcesFound found => new SseItem<object>(found.Sources, "sources"),
                ToolCalled tool => new SseItem<object>(tool, "tool"),
                AnswerDelta delta => new SseItem<object>(delta, "delta"),
                AnswerCompleted completed => new SseItem<object>(completed, "done"),
                AnswerFailed failed => new SseItem<object>(failed, "error"),
                _ => throw new InvalidOperationException($"Unknown chat event {chatEvent.GetType().Name}."),
            };
        }
    }

    private static IResult NotFound() =>
        Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Conversation not found.");
}
