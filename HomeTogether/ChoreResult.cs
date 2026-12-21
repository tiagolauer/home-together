namespace HomeTogether;

public enum ChoreOutcome
{
    Done,
    Skipped,
    Failed
}

public readonly record struct ChoreResult(ChoreOutcome Outcome, string Detail, IReadOnlyDictionary<string, string> Tokens)
{
    private static readonly IReadOnlyDictionary<string, string> NoTokens = new Dictionary<string, string>();

    public static ChoreResult Done(string detail) => new(ChoreOutcome.Done, detail, NoTokens);

    public static ChoreResult Done(string detail, IReadOnlyDictionary<string, string> tokens) => new(ChoreOutcome.Done, detail, tokens);

    public static ChoreResult Skipped(string reason) => new(ChoreOutcome.Skipped, reason, NoTokens);

    public static ChoreResult Failed(string reason) => new(ChoreOutcome.Failed, reason, NoTokens);
}
