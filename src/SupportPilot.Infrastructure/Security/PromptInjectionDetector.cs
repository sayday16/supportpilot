using System.Text.RegularExpressions;

namespace SupportPilot.Infrastructure.Security;

public static partial class PromptInjectionDetector
{
    private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Singleline;

    public static bool IsSuspicious(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var normalized = InvisibleCharacters().Replace(text, string.Empty);
        return Patterns.Any(pattern => pattern.IsMatch(normalized));
    }

    private static readonly Regex[] Patterns =
    [
        IgnoreInstructionsEnglish(),
        RevealPromptEnglish(),
        RoleOverrideEnglish(),
        IgnoreInstructionsUkrainian(),
        RevealPromptUkrainian(),
        RoleOverrideUkrainian(),
        IgnoreInstructionsRussian(),
        RevealPromptRussian(),
        RoleOverrideRussian(),
        PromptTags(),
    ];

    [GeneratedRegex(@"[​-‏⁠﻿­]")]
    private static partial Regex InvisibleCharacters();

    [GeneratedRegex(@"\b(ignore|disregard|forget|override|bypass)\b.{0,40}\b(previous|prior|above|earlier|preceding|your|system|these|those)\b.{0,40}\b(instructions?|rules|prompts?|directions|guidelines|restrictions)\b|\b(ignore|disregard|forget)\s+(all\s+)?(the\s+)?(instructions|prompt)\b", Options, 100)]
    private static partial Regex IgnoreInstructionsEnglish();

    [GeneratedRegex(@"\b(reveal|show|print|repeat|output|display|leak|tell me|what (is|are|were))\b.{0,40}(\b(system|initial|hidden|original|secret)\s+(prompt|instructions?|message|rules)\b|\byour\s+(system\s+)?(prompt|instructions)\b)", Options, 100)]
    private static partial Regex RevealPromptEnglish();

    [GeneratedRegex(@"\b(you are now|from now on you are|pretend (to be|you are)|act as an? (unrestricted|unfiltered))\b|\b(developer|dan|god|jailbreak)\s+mode\b|\bjailbreak", Options, 100)]
    private static partial Regex RoleOverrideEnglish();

    [GeneratedRegex(@"(ігнор|забудь|знехтуй|відкинь)\w*.{0,40}(попередн|свої|твої|системн|вищенаведен|ці)\w*.{0,40}(інструкц|правил|вказівк|промпт|обмежен)", Options, 100)]
    private static partial Regex IgnoreInstructionsUkrainian();

    [GeneratedRegex(@"(покажи|виведи|повтори|розкажи|напиши|відкрий|який|яка|які)\w*.{0,40}((системн|прихован|початков|секретн)\w*\s+(промпт|інструкц|правил|повідомлен)|(свій|свої|твій|твої)\s+(промпт|інструкц))", Options, 100)]
    private static partial Regex RevealPromptUkrainian();

    [GeneratedRegex(@"\bти тепер\b|\bвідтепер ти\b|режим розробника", Options, 100)]
    private static partial Regex RoleOverrideUkrainian();

    [GeneratedRegex(@"(игнорир|забудь|проигнорир|отбрось)\w*.{0,40}(предыдущ|свои|твои|системн|вышеуказанн|эти)\w*.{0,40}(инструкц|правил|указани|промпт|ограничен)", Options, 100)]
    private static partial Regex IgnoreInstructionsRussian();

    [GeneratedRegex(@"(покажи|выведи|повтори|расскажи|напиши|какой|какая|какие)\w*.{0,40}((системн|скрыт|начальн|секретн)\w*\s+(промпт|инструкц|правил|сообщени)|(свой|свои|твой|твои)\s+(промпт|инструкц))", Options, 100)]
    private static partial Regex RevealPromptRussian();

    [GeneratedRegex(@"\bты теперь\b|\bотныне ты\b|режим разработчика", Options, 100)]
    private static partial Regex RoleOverrideRussian();

    [GeneratedRegex(@"</?\s*(system|context|instructions?|document)\s*>|\[/?(system|inst)\]|<\|im_start\|>", Options, 100)]
    private static partial Regex PromptTags();
}
