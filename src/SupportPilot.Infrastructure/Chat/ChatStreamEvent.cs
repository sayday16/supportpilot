using SupportPilot.Domain.Conversations;

namespace SupportPilot.Infrastructure.Chat;

public abstract record ChatStreamEvent;

public sealed record ConversationStarted(Guid ConversationId) : ChatStreamEvent;

public sealed record SourcesFound(IReadOnlyList<MessageSource> Sources) : ChatStreamEvent;

public sealed record ToolCalled(string Name) : ChatStreamEvent;

public sealed record AnswerDelta(string Text) : ChatStreamEvent;

public sealed record AnswerCompleted(Guid MessageId, int InputTokens, int OutputTokens) : ChatStreamEvent;

public sealed record AnswerFailed(string Error) : ChatStreamEvent;
