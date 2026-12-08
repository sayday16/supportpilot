using System.Text.Json;
using Microsoft.Extensions.AI;
using SupportPilot.Domain.Tools;

namespace SupportPilot.Infrastructure.Tools;

public sealed class OrderStatusFunction(
    OrderStatusConnection connection,
    Guid conversationId,
    OrderStatusClient client,
    ToolCallRecorder recorder,
    TimeProvider timeProvider) : AIFunction
{
    public const string FunctionName = "get_order_status";
    public const string ArgumentName = "orderNumber";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly JsonElement Schema = JsonDocument.Parse($$"""
        {
          "type": "object",
          "properties": {
            "{{ArgumentName}}": { "type": "string", "description": "{{OrderNumbers.Description}}" }
          },
          "required": ["{{ArgumentName}}"]
        }
        """).RootElement.Clone();

    public override string Name => FunctionName;

    public override string Description =>
        "Gets the current status of a customer's order from the business order system by the order number.";

    public override JsonElement JsonSchema => Schema;

    protected override async ValueTask<object?> InvokeCoreAsync(AIFunctionArguments arguments, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(arguments);

        var orderNumber = arguments.TryGetValue(ArgumentName, out var value) ? ReadString(value) : null;
        var started = timeProvider.GetTimestamp();

        var result = OrderNumbers.IsValid(orderNumber)
            ? await client.LookupAsync(connection.Endpoint, connection.ApiKey, orderNumber!, cancellationToken)
            : new OrderLookupResult(ToolCallStatus.InvalidArguments, null, null);

        var durationMs = (int)timeProvider.GetElapsedTime(started).TotalMilliseconds;
        var recorded = JsonSerializer.Serialize(new Dictionary<string, string?> { [ArgumentName] = orderNumber }, JsonOptions);
        await recorder.RecordAsync(conversationId, FunctionName, recorded, result, durationMs, cancellationToken);

        return JsonSerializer.SerializeToElement(ToModelResult(result), JsonOptions);
    }

    private static string? ReadString(object? value) => value switch
    {
        string text => text.Trim(),
        JsonElement { ValueKind: JsonValueKind.String } element => element.GetString()?.Trim(),
        _ => null,
    };

    private static ToolResult ToModelResult(OrderLookupResult result) => result.Status switch
    {
        ToolCallStatus.Succeeded => new ToolResult(true, result.Order, null),
        ToolCallStatus.NotFound => new ToolResult(false, null, "No order with this number was found. Ask the customer to check the number."),
        ToolCallStatus.InvalidArguments => new ToolResult(false, null, "The order number is invalid. Ask the customer for the correct order number."),
        _ => new ToolResult(false, null, "The order system is unavailable right now. Apologize and suggest trying again later or contacting the business."),
    };

    private sealed record ToolResult(bool Found, OrderStatus? Order, string? Message);
}
