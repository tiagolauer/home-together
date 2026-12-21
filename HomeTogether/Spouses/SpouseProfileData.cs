namespace HomeTogether.Spouses;

public sealed class SpouseProfileData
{
    public Dictionary<string, double>? ChoreWeights { get; set; } = new();

    public List<string>? Intro { get; set; } = new();

    public Dictionary<string, List<string>>? Chores { get; set; } = new();

    public List<string>? Accept { get; set; } = new();

    public List<string>? Refuse { get; set; } = new();
}
