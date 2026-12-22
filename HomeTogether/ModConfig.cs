namespace HomeTogether;

public sealed class ModConfig
{
    private Dictionary<string, ChoreSettings?> chores = DefaultChores();

    public int MinHearts { get; set; } = 10;

    public int MaxChoresPerDay { get; set; } = 3;

    public bool AllSpousesHelp { get; set; } = true;

    public bool SpouseDialogue { get; set; } = true;

    public bool SpousePreferences { get; set; } = true;

    public bool AllowRequests { get; set; } = true;

    public bool ShowHudMessages { get; set; }

    public int BirthdayGiftFriendship { get; set; } = 80;

    public int DebrisPerDay { get; set; } = 10;

    public Dictionary<string, ChoreSettings?> Chores
    {
        get => chores;
        set => chores = value is null ? DefaultChores() : IgnoringCase(value);
    }

    public IReadOnlyList<string> UnknownChoreNames() =>
        Chores.Keys.Except(Enum.GetNames<ChoreId>(), StringComparer.OrdinalIgnoreCase).ToList();

    public ChoreSettings SettingsFor(ChoreId id)
    {
        if (Chores.TryGetValue(id.ToString(), out ChoreSettings? settings) && settings is not null)
            return settings;

        ChoreSettings created = DefaultSettingsFor(id);
        Chores[id.ToString()] = created;
        return created;
    }

    private static Dictionary<string, ChoreSettings?> DefaultChores() =>
        IgnoringCase(Enum.GetValues<ChoreId>().Select(id => new KeyValuePair<string, ChoreSettings?>(id.ToString(), DefaultSettingsFor(id))));

    private static Dictionary<string, ChoreSettings?> IgnoringCase(IEnumerable<KeyValuePair<string, ChoreSettings?>> entries)
    {
        Dictionary<string, ChoreSettings?> result = new(StringComparer.OrdinalIgnoreCase);
        foreach ((string name, ChoreSettings? settings) in entries)
            result[name] = settings;

        return result;
    }

    private static ChoreSettings DefaultSettingsFor(ChoreId id) => id switch
    {
        ChoreId.WaterCrops => new ChoreSettings { DailyChance = 0.4 },
        ChoreId.FeedAnimals => new ChoreSettings { DailyChance = 0.3 },
        ChoreId.PetAnimals => new ChoreSettings { DailyChance = 0.3 },
        ChoreId.FillPetBowl => new ChoreSettings { DailyChance = 0.5 },
        ChoreId.WaterSlimes => new ChoreSettings { DailyChance = 0.3 },
        ChoreId.RepairFences => new ChoreSettings { DailyChance = 0.1 },
        ChoreId.MakeBreakfast => new ChoreSettings { DailyChance = 0.2 },
        ChoreId.BirthdayGift => new ChoreSettings { DailyChance = 0.5 },
        ChoreId.CollectAnimalProducts => new ChoreSettings { Enabled = false, DailyChance = 0.5 },
        ChoreId.ClearDebris => new ChoreSettings { Enabled = false, DailyChance = 0.3 },
        ChoreId.RefillCrabPots => new ChoreSettings { Enabled = false, DailyChance = 0.4 },
        _ => new ChoreSettings { Enabled = false }
    };
}
