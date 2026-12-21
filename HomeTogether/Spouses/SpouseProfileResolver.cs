using StardewModdingAPI;
using StardewValley;

namespace HomeTogether.Spouses;

public sealed class SpouseProfileResolver
{
    private readonly string assetName;
    private readonly IMonitor monitor;
    private readonly HashSet<string> reportedProblems = new();

    public SpouseProfileResolver(string assetName, IMonitor monitor)
    {
        this.assetName = assetName;
        this.monitor = monitor;
    }

    public Result<SpouseProfile> Resolve(NPC spouse)
    {
        Result<Dictionary<string, SpouseProfileData>> loaded = Load();
        if (!loaded.IsSuccess || loaded.Value is null)
            return Result<SpouseProfile>.Fail(loaded.Error ?? $"could not load {assetName}");

        Dictionary<string, SpouseProfileData> profiles = loaded.Value;
        profiles.TryGetValue(SpouseProfileAsset.DefaultProfileKey, out SpouseProfileData? fallback);
        profiles.TryGetValue(spouse.Name, out SpouseProfileData? own);

        return Result<SpouseProfile>.Ok(new SpouseProfile(
            MergeWeights(fallback, own, spouse.Name),
            MergeLines(fallback?.Intro, own?.Intro),
            MergeChoreLines(fallback, own, spouse.Name),
            MergeLines(fallback?.Accept, own?.Accept),
            MergeLines(fallback?.Refuse, own?.Refuse)));
    }

    private Result<Dictionary<string, SpouseProfileData>> Load()
    {
        try
        {
            return Result<Dictionary<string, SpouseProfileData>>.Ok(Game1.content.Load<Dictionary<string, SpouseProfileData>>(assetName));
        }
        catch (Exception exception)
        {
            return Result<Dictionary<string, SpouseProfileData>>.Fail($"could not load {assetName}: {exception}");
        }
    }

    private Dictionary<ChoreId, double> MergeWeights(SpouseProfileData? fallback, SpouseProfileData? own, string spouse)
    {
        Dictionary<ChoreId, double> merged = ParseWeights(fallback?.ChoreWeights, SpouseProfileAsset.DefaultProfileKey);
        foreach ((ChoreId id, double weight) in ParseWeights(own?.ChoreWeights, spouse))
            merged[id] = weight;

        return merged;
    }

    private Dictionary<ChoreId, double> ParseWeights(Dictionary<string, double>? raw, string profile)
    {
        Dictionary<ChoreId, double> weights = new();
        foreach ((string key, double weight) in raw ?? new Dictionary<string, double>())
        {
            if (!TryParseChore(key, profile, out ChoreId id))
                continue;

            if (double.IsNaN(weight) || weight < 0)
            {
                ReportOnce($"{profile}.ChoreWeights.{key}", $"Profile '{profile}' has an invalid weight {weight} for {key}; it must be 0 or more. Using the default.");
                continue;
            }

            weights[id] = weight;
        }

        return weights;
    }

    private static List<string> MergeLines(IEnumerable<string>? fallback, IEnumerable<string>? own)
    {
        List<string> ownLines = Clean(own);
        return ownLines.Count > 0 ? ownLines : Clean(fallback);
    }

    private Dictionary<ChoreId, IReadOnlyList<string>> MergeChoreLines(SpouseProfileData? fallback, SpouseProfileData? own, string spouse)
    {
        Dictionary<ChoreId, IReadOnlyList<string>> merged = ParseChoreLines(fallback?.Chores, SpouseProfileAsset.DefaultProfileKey);
        foreach ((ChoreId id, IReadOnlyList<string> lines) in ParseChoreLines(own?.Chores, spouse))
            merged[id] = lines;

        return merged;
    }

    private Dictionary<ChoreId, IReadOnlyList<string>> ParseChoreLines(Dictionary<string, List<string>>? raw, string profile)
    {
        Dictionary<ChoreId, IReadOnlyList<string>> lines = new();
        foreach ((string key, List<string>? options) in raw ?? new Dictionary<string, List<string>>())
        {
            if (!TryParseChore(key, profile, out ChoreId id))
                continue;

            List<string> cleaned = Clean(options);
            if (cleaned.Count > 0)
                lines[id] = cleaned;
        }

        return lines;
    }

    private bool TryParseChore(string key, string profile, out ChoreId id)
    {
        id = default;
        string? name = Enum.GetNames<ChoreId>().FirstOrDefault(candidate => candidate.Equals(key, StringComparison.OrdinalIgnoreCase));
        if (name is null)
        {
            ReportOnce($"{profile}.chore.{key}", $"Profile '{profile}' mentions unknown chore '{key}'. Known chores: {string.Join(", ", Enum.GetNames<ChoreId>())}.");
            return false;
        }

        id = Enum.Parse<ChoreId>(name);
        return true;
    }

    private static List<string> Clean(IEnumerable<string>? lines) =>
        (lines ?? Enumerable.Empty<string>()).Where(line => !string.IsNullOrWhiteSpace(line)).ToList();

    private void ReportOnce(string problemKey, string message)
    {
        if (reportedProblems.Add(problemKey))
            monitor.Log(message, LogLevel.Warn);
    }
}
