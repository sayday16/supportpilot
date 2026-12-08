using System.Text.RegularExpressions;

namespace SupportPilot.Infrastructure.Tools;

public static partial class OrderNumbers
{
    public const string Description = "Order number: 3 to 32 letters, digits or dashes, for example SP-1001.";

    public static bool IsValid(string? orderNumber) => orderNumber is not null && Pattern().IsMatch(orderNumber);

    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9-]{2,31}$")]
    private static partial Regex Pattern();
}
