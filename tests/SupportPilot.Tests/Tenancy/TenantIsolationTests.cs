using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using SupportPilot.Api.Users;
using SupportPilot.Domain.Users;
using SupportPilot.Infrastructure.Persistence;
using SupportPilot.Tests.Infrastructure;

namespace SupportPilot.Tests.Tenancy;

[Collection(ApiTestGroup.Name)]
public sealed class TenantIsolationTests(ApiFactory factory)
{
    [Fact]
    public async Task Users_endpoint_returns_only_users_of_current_tenant()
    {
        var first = await factory.CreateClient().RegisterAndLoginAsync("First");
        var second = await factory.CreateClient().RegisterAndLoginAsync("Second");

        var users = await factory.CreateClient()
            .WithToken(first.AccessToken)
            .GetFromJsonAsync<List<UserResponse>>("/api/users");

        Assert.NotNull(users);
        var user = Assert.Single(users);
        Assert.Equal(first.UserId, user.Id);
        Assert.DoesNotContain(users, u => u.Id == second.UserId);
    }

    [Fact]
    public async Task Users_endpoint_requires_authentication()
    {
        var response = await factory.CreateClient().GetAsync(new Uri("/api/users", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Query_filter_hides_rows_of_other_tenants()
    {
        var first = await factory.CreateClient().RegisterAndLoginAsync("First");
        var second = await factory.CreateClient().RegisterAndLoginAsync("Second");

        await using var dbContext = CreateDbContext(first.TenantId);

        var visibleIds = await dbContext.Users.Select(u => u.Id).ToListAsync();

        Assert.Contains(first.UserId, visibleIds);
        Assert.DoesNotContain(second.UserId, visibleIds);
    }

    [Fact]
    public async Task Query_filter_returns_nothing_without_tenant()
    {
        await factory.CreateClient().RegisterAndLoginAsync("Anyone");

        await using var dbContext = CreateDbContext(null);

        Assert.False(await dbContext.Users.AnyAsync());
    }

    [Fact]
    public async Task Saving_entity_of_other_tenant_throws()
    {
        var first = await factory.CreateClient().RegisterAndLoginAsync("First");
        var second = await factory.CreateClient().RegisterAndLoginAsync("Second");

        await using var dbContext = CreateDbContext(first.TenantId);
        dbContext.Users.Add(new User(second.TenantId, $"{Guid.NewGuid():N}@example.com", UserRole.Member, DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<InvalidOperationException>(() => dbContext.SaveChangesAsync());
    }

    private SupportPilotDbContext CreateDbContext(Guid? tenantId)
    {
        var options = new DbContextOptionsBuilder<SupportPilotDbContext>()
            .UseNpgsql(factory.ConnectionString, npgsql => npgsql.UseVector())
            .Options;

        return new SupportPilotDbContext(options, new TestTenant(tenantId));
    }
}
