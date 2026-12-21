using StardewModdingAPI;
using StardewModdingAPI.Events;

namespace HomeTogether.Spouses;

public sealed class SpouseProfileAsset
{
    public const string DefaultProfileKey = "Default";

    private const string AssetNameFormat = "Mods/{0}/Spouses";
    private const string DefaultsFile = "assets/spouses.json";

    private readonly IModHelper helper;
    private readonly IMonitor monitor;
    private readonly HashSet<string> reportedMissingKeys = new();

    public SpouseProfileAsset(IModHelper helper, IMonitor monitor, IManifest manifest)
    {
        this.helper = helper;
        this.monitor = monitor;
        Name = string.Format(AssetNameFormat, manifest.UniqueID);
    }

    public string Name { get; }

    public void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo(Name))
            return;

        e.LoadFrom(BuildDefaults, AssetLoadPriority.Exclusive);
    }

    private Dictionary<string, SpouseProfileData> BuildDefaults()
    {
        Dictionary<string, SpouseProfileData> source = helper.ModContent.Load<Dictionary<string, SpouseProfileData>>(DefaultsFile);
        return source.ToDictionary(entry => entry.Key, entry => Translate(entry.Key, entry.Value));
    }

    private SpouseProfileData Translate(string spouse, SpouseProfileData keys)
    {
        return new SpouseProfileData
        {
            ChoreWeights = new Dictionary<string, double>(keys.ChoreWeights ?? new Dictionary<string, double>()),
            Intro = TranslateAll(spouse, keys.Intro),
            Accept = TranslateAll(spouse, keys.Accept),
            Refuse = TranslateAll(spouse, keys.Refuse),
            Chores = (keys.Chores ?? new Dictionary<string, List<string>>())
                .ToDictionary(entry => entry.Key, entry => TranslateAll(spouse, entry.Value))
        };
    }

    private List<string> TranslateAll(string spouse, IEnumerable<string>? keys)
    {
        List<string> texts = new();
        foreach (string key in keys ?? Enumerable.Empty<string>())
        {
            Translation translation = helper.Translation.Get(key);
            if (!translation.HasValue())
            {
                if (reportedMissingKeys.Add(key))
                    monitor.Log($"Default profile '{spouse}' points to missing translation '{key}'.", LogLevel.Warn);
                continue;
            }

            texts.Add(translation.ToString());
        }

        return texts;
    }
}
