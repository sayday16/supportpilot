using Microsoft.EntityFrameworkCore;
using SupportPilot.Infrastructure.Persistence;

namespace SupportPilot.Api.Users;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/users", GetUsersAsync)
            .WithTags("Users")
            .RequireAuthorization()
            .Produces<IReadOnlyList<UserResponse>>();

        return app;
    }

    private static async Task<IReadOnlyList<UserResponse>> GetUsersAsync(
        SupportPilotDbContext dbContext,
        CancellationToken cancellationToken) =>
        await dbContext.Users
            .AsNoTracking()
            .OrderBy(u => u.CreatedAt)
            .Select(u => new UserResponse(u.Id, u.Email, u.Role.ToString(), u.CreatedAt))
            .ToListAsync(cancellationToken);
}
