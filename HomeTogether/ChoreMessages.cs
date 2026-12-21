using System.Text.RegularExpressions;
using HomeTogether.Spouses;
using StardewModdingAPI;
using StardewValley;

namespace HomeTogether;

public sealed class ChoreMessages
{
    private const string SpouseToken = "spouse";
    private const string ChoresToken = "chores";
    private const string HudPrefix = "hud.";
    private const string DialoguePrefix = "dialogue.";
    private const string DialogueIntroKey = "dialogue.intro";
    private const string DialogueSeparatorKey = "dialogue.separator";
    private const string DialogueAndKey = "dialogue.and";
    private const string DialogueMoreKey = "dialogue.more";
    private const int MaxListedChores = 3;
    private const int ListedWhenShortened = 2;

    private static readonly Regex TokenPattern = new(@"\{\{\s*(?<name>\w+)\s*\}\}|\{(?<name>\w+)\}", RegexOptions.Compiled);

    private readonly ITranslationHelper translations;

    public ChoreMessages(ITranslationHelper translations)
    {
        this.translations = translations;
    }

    public string HudFor(CompletedChore completed, NPC spouse)
    {
        Dictionary<string, string> tokens = new(completed.Result.Tokens)
        {
            [SpouseToken] = spouse.displayName
        };

        return translations.Get(HudPrefix + completed.Id, tokens).ToString();
    }

    public string DialogueFor(IReadOnlyList<CompletedChore> completed, SpouseProfile profile, Random random)
    {
        List<string> parts = completed
            .Select(chore => FillTokens(ChoreLine(chore.Id, profile, random), chore.Result.Tokens))
            .ToList();

        if (parts.Count > MaxListedChores)
            parts = parts.Take(ListedWhenShortened).Append(translations.Get(DialogueMoreKey).ToString()).ToList();

        string intro = profile.PickIntro(random) ?? translations.Get(DialogueIntroKey).ToString();
        Dictionary<string, string> tokens = new() { [ChoresToken] = JoinNaturally(parts) };
        return FillTokens(intro, tokens);
    }

    private string ChoreLine(ChoreId id, SpouseProfile profile, Random random) =>
        profile.PickChoreLine(id, random) ?? translations.Get(DialoguePrefix + id).ToString();

    private static string FillTokens(string text, IReadOnlyDictionary<string, string> tokens) =>
        TokenPattern.Replace(text, match => tokens.TryGetValue(match.Groups["name"].Value, out string? value) ? value : match.Value);

    private string JoinNaturally(IReadOnlyList<string> parts)
    {
        if (parts.Count == 1)
            return parts[0];

        string separator = translations.Get(DialogueSeparatorKey).ToString();
        string and = translations.Get(DialogueAndKey).ToString();
        string head = string.Join(separator + " ", parts.Take(parts.Count - 1));
        return $"{head} {and} {parts[^1]}";
    }
}
