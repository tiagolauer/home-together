namespace HomeTogether;

public sealed class ChoreReportMessage
{
    public const string Type = "ChoreReport";

    public List<ReportedChore> Chores { get; set; } = new();
}

public sealed class ReportedChore
{
    public ChoreId Id { get; set; }

    public Dictionary<string, string> Tokens { get; set; } = new();

    public string? Spouse { get; set; }
}
