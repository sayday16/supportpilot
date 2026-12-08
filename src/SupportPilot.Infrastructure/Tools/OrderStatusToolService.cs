using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SupportPilot.Domain.Tools;
using SupportPilot.Infrastructure.Persistence;
using SupportPilot.Infrastructure.Tenancy;

namespace SupportPilot.Infrastructure.Tools;

public sealed class OrderStatusToolService(
    SupportPilotDbContext dbContext,
    ICurrentTenant currentTenant,
    IDataProtectionProvider dataProtectionProvider,
    OrderStatusClient client,
    IOptions<ToolOptions> options,
    TimeProvider timeProvider)
{
    public const int ApiKeyMaxLength = 500;

    private readonly IDataProtector _protector = dataProtectionProvider.CreateProtector("SupportPilot.Tools.OrderStatus.ApiKey");

    public Task<OrderStatusTool?> GetAsync(CancellationToken cancellationToken) =>
        dbContext.OrderStatusTools.AsNoTracking().SingleOrDefaultAsync(cancellationToken);

    public async Task<OrderStatusToolResult> SaveAsync(
        string endpoint,
        string? apiKey,
        bool isEnabled,
        CancellationToken cancellationToken)
    {
        var tenantId = currentTenant.TenantId ?? throw new InvalidOperationException("Current tenant is not set.");

        var error = EndpointPolicy.Validate(endpoint, options.Value.AllowLocalEndpoints);
        if (error is not null)
        {
            return new OrderStatusToolResult(null, error);
        }

        if (apiKey?.Length > ApiKeyMaxLength)
        {
            return new OrderStatusToolResult(null, $"API key must be at most {ApiKeyMaxLength} characters.");
        }

        var now = timeProvider.GetUtcNow();
        var tool = await dbContext.OrderStatusTools.SingleOrDefaultAsync(cancellationToken);
        if (tool is null)
        {
            tool = new OrderStatusTool(tenantId, endpoint, Protect(apiKey), isEnabled, now);
            dbContext.OrderStatusTools.Add(tool);
        }
        else
        {
            tool.Update(endpoint, isEnabled, now);
            if (apiKey is not null)
            {
                tool.SetProtectedApiKey(Protect(apiKey), now);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new OrderStatusToolResult(tool, null);
    }

    public async Task<bool> DeleteAsync(CancellationToken cancellationToken) =>
        await dbContext.OrderStatusTools.ExecuteDeleteAsync(cancellationToken) > 0;

    public async Task<OrderStatusConnection?> GetEnabledAsync(CancellationToken cancellationToken)
    {
        var tool = await dbContext.OrderStatusTools
            .AsNoTracking()
            .SingleOrDefaultAsync(t => t.IsEnabled, cancellationToken);

        return tool is null ? null : ToConnection(tool);
    }

    public async Task<OrderLookupResult?> TestAsync(string orderNumber, CancellationToken cancellationToken)
    {
        var tool = await GetAsync(cancellationToken);
        if (tool is null)
        {
            return null;
        }

        var connection = ToConnection(tool);
        return await client.LookupAsync(connection.Endpoint, connection.ApiKey, orderNumber, cancellationToken);
    }

    private OrderStatusConnection ToConnection(OrderStatusTool tool) =>
        new(tool.Endpoint, tool.ProtectedApiKey is null ? null : _protector.Unprotect(tool.ProtectedApiKey));

    private string? Protect(string? apiKey) => string.IsNullOrEmpty(apiKey) ? null : _protector.Protect(apiKey);
}
