using StardewModdingAPI;

namespace HomeTogether.Integrations;

public sealed class ConfigMenu
{
    private const string GenericModConfigMenuId = "spacechase0.GenericModConfigMenu";
    private const int MaxHearts = 14;
    private const int MaxFriendshipBonus = 250;
    private const int FriendshipStep = 10;
    private const float ChanceStep = 0.05f;
    private const float PercentFactor = 100f;
    private const int MaxDebrisPerDay = 50;

    private readonly IModHelper helper;
    private readonly IManifest manifest;
    private readonly Func<ModConfig> current;
    private readonly Action reset;
    private readonly Action save;

    public ConfigMenu(IModHelper helper, IManifest manifest, Func<ModConfig> current, Action reset, Action save)
    {
        this.helper = helper;
        this.manifest = manifest;
        this.current = current;
        this.reset = reset;
        this.save = save;
    }

    public bool TryRegister()
    {
        IGenericModConfigMenuApi? api = helper.ModRegistry.GetApi<IGenericModConfigMenuApi>(GenericModConfigMenuId);
        if (api is null)
            return false;

        api.Register(manifest, reset, save);
        AddGeneralOptions(api);

        foreach (ChoreId id in Enum.GetValues<ChoreId>())
            AddChoreOptions(api, id);

        return true;
    }

    private void AddGeneralOptions(IGenericModConfigMenuApi api)
    {
        api.AddSectionTitle(manifest, () => T("config.section.general"));
        api.AddNumberOption(manifest, () => current().MinHearts, value => current().MinHearts = value, () => T("config.min-hearts"), () => T("config.min-hearts.tooltip"), 0, MaxHearts);
        api.AddNumberOption(manifest, () => current().MaxChoresPerDay, value => current().MaxChoresPerDay = value, () => T("config.max-chores"), () => T("config.max-chores.tooltip"), 1, Enum.GetValues<ChoreId>().Length);
        api.AddBoolOption(manifest, () => current().AllSpousesHelp, value => current().AllSpousesHelp = value, () => T("config.all-spouses"), () => T("config.all-spouses.tooltip"));
        api.AddBoolOption(manifest, () => current().SpouseDialogue, value => current().SpouseDialogue = value, () => T("config.spouse-dialogue"), () => T("config.spouse-dialogue.tooltip"));
        api.AddBoolOption(manifest, () => current().SpousePreferences, value => current().SpousePreferences = value, () => T("config.spouse-preferences"), () => T("config.spouse-preferences.tooltip"));
        api.AddBoolOption(manifest, () => current().AllowRequests, value => current().AllowRequests = value, () => T("config.allow-requests"), () => T("config.allow-requests.tooltip"));
        api.AddBoolOption(manifest, () => current().ShowHudMessages, value => current().ShowHudMessages = value, () => T("config.hud-messages"), () => T("config.hud-messages.tooltip"));
        api.AddNumberOption(manifest, () => current().BirthdayGiftFriendship, value => current().BirthdayGiftFriendship = value, () => T("config.birthday-friendship"), () => T("config.birthday-friendship.tooltip"), 0, MaxFriendshipBonus, FriendshipStep);
    }

    private void AddChoreOptions(IGenericModConfigMenuApi api, ChoreId id)
    {
        api.AddSectionTitle(manifest, () => T($"config.chore.{id}"));
        api.AddBoolOption(manifest, () => current().SettingsFor(id).Enabled, value => current().SettingsFor(id).Enabled = value, () => T("config.chore.enabled"));
        api.AddNumberOption(
            manifest,
            () => (float)current().SettingsFor(id).DailyChance,
            value => current().SettingsFor(id).DailyChance = Math.Round(value, 2),
            () => T("config.chore.chance"),
            () => T("config.chore.chance.tooltip"),
            0f,
            1f,
            ChanceStep,
            value => $"{Math.Round(value * PercentFactor)}%");

        if (id == ChoreId.ClearDebris)
            api.AddNumberOption(manifest, () => current().DebrisPerDay, value => current().DebrisPerDay = value, () => T("config.debris-per-day"), () => T("config.debris-per-day.tooltip"), 1, MaxDebrisPerDay);
    }

    private string T(string key) => helper.Translation.Get(key).ToString();
}
