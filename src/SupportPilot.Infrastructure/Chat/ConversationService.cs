using Microsoft.EntityFrameworkCore;
using SupportPilot.Domain.Conversations;
using SupportPilot.Domain.Tools;
using SupportPilot.Infrastructure.Persistence;

namespace SupportPilot.Infrastructure.Chat;

public sealed class ConversationService(SupportPilotDbContext dbContext)
{
    public async Task<IReadOnlyList<Conversation>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.Conversations
            .AsNoTracking()
            .OrderByDescending(c => c.UpdatedAt)
            .Take(100)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Message>?> GetMessagesAsync(Guid conversationId, CancellationToken cancellationToken)
    {
        var exists = await dbContext.Conversations.AnyAsync(c => c.Id == conversationId, cancellationToken);
        if (!exists)
        {
            return null;
        }

        return await dbContext.Messages
            .AsNoTracking()
            .Where(m => m.ConversationId == conversationId)
            .OrderBy(m => m.CreatedAt).ThenBy(m => m.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ToolCall>?> GetToolCallsAsync(Guid conversationId, CancellationToken cancellationToken)
    {
        var exists = await dbContext.Conversations.AnyAsync(c => c.Id == conversationId, cancellationToken);
        if (!exists)
        {
            return null;
        }

        return await dbContext.ToolCalls
            .AsNoTracking()
            .Where(c => c.ConversationId == conversationId)
            .OrderBy(c => c.CreatedAt).ThenBy(c => c.Id)
            .ToListAsync(cancellationToken);
    }
}
