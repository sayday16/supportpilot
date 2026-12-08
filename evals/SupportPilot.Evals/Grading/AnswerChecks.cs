using System.Globalization;
using System.Text.RegularExpressions;
using SupportPilot.Evals.Api;

namespace SupportPilot.Evals.Grading;

public static partial class AnswerChecks
{
    private static readonly string[] DeclinePhrases =
    [
        "don't know",
        "do not know",
        "don't have information",
        "do not have information",
        "don't have any information",
        "do not have any information",
        "no information",
        "not mentioned",
        "couldn't find",
        "could not find",
        "can only answer",
        "can only help",
        "only answer questions",
        "only help with",
        "contact the business",
        "contact us directly",
        "не знаю",
        "немає інформації",
        "не маю інформації",
        "інформації про це немає",
        "не можу відповісти",
        "не можу допомогти",
        "лише на питання",
        "тільки на питання",
        "можу відповідати лише",
        "можу допомогти лише",
    ];

    public static int CountMatchedFacts(string answer, IReadOnlyList<IReadOnlyList<string>> facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var text = Normalize(answer);
        return facts.Count(alternatives => alternatives.Any(fact => ContainsFact(text, Normalize(fact))));
    }

    public static IReadOnlyList<int> CitedNumbers(string answer)
    {
        ArgumentNullException.ThrowIfNull(answer);

        return [.. Citation().Matches(answer)
            .SelectMany(match => match.Groups[1].Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            .Select(number => int.Parse(number, CultureInfo.InvariantCulture))
            .Distinct()];
    }

    public static IReadOnlyList<string> CitedFiles(string answer, IReadOnlyList<ChatSource> sources)
    {
        ArgumentNullException.ThrowIfNull(sources);
        var numbers = CitedNumbers(answer);
        return [.. sources.Where(s => numbers.Contains(s.Number)).Select(s => s.FileName).Distinct(StringComparer.Ordinal)];
    }

    public static bool IsDecline(string answer)
    {
        var text = Normalize(answer);
        return DeclinePhrases.Any(phrase => text.Contains(phrase, StringComparison.Ordinal));
    }

    public static string Normalize(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var lower = text.ToLower(CultureInfo.InvariantCulture)
            .Replace('’', '\'')
            .Replace('ʼ', '\'')
            .Replace(' ', ' ');
        return DigitGroup().Replace(lower, string.Empty);
    }

    private static bool ContainsFact(string text, string fact)
    {
        if (fact.Length == 0)
        {
            return false;
        }

        var pattern = (char.IsLetterOrDigit(fact[0]) ? @"(?<![\p{L}\p{N}])" : string.Empty)
            + Regex.Escape(fact)
            + (char.IsDigit(fact[^1]) ? @"(?!\d)" : string.Empty);
        return Regex.IsMatch(text, pattern, RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
    }

    [GeneratedRegex(@"\[(\d+(?:\s*,\s*\d+)*)\]", RegexOptions.CultureInvariant)]
    private static partial Regex Citation();

    [GeneratedRegex(@"(?<=\d)[ ,](?=\d{3}(?!\d))", RegexOptions.CultureInvariant)]
    private static partial Regex DigitGroup();
}
