using System.ComponentModel.DataAnnotations;
using SupportPilot.Domain.Tools;
using SupportPilot.Infrastructure.Tools;

namespace SupportPilot.Api.Tools;

public sealed record SaveOrderStatusToolRequest(
    [property: Required, StringLength(OrderStatusTool.EndpointMaxLength)] string Endpoint,
    [property: StringLength(OrderStatusToolService.ApiKeyMaxLength)] string? ApiKey,
    bool IsEnabled);
