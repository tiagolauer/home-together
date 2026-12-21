using HomeTogether.Integrations;
using HomeTogether.Spouses;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace HomeTogether;

public sealed class ModEntry : Mod
{
    private const string RunCommandName = "hometogether_run";
    private const string RunCommandHelp = "Runs chores right now, ignoring chances and the daily limit.\n\nUsage: hometogether_run [all|<chore>]\nChores: WaterCrops, FeedAnimals, PetAnimals, FillPetBowl, WaterSlimes, RepairFences, MakeBreakfast, BirthdayGift, CollectAnimalProducts, ClearDebris, RefillCrabPots";
    private const string AllChoresArgument = "all";

    private readonly Queue<string> pendingHudMessages = new();
    private ModConfig config = new();
    private ChoreRunner? runner;
    private ChoreMessages? messages;
    private SpouseProfileResolver? profiles;

    public override void Entry(IModHelper helper)
    {
        config = helper.ReadConfig<ModConfig>();
        runner = new ChoreRunner(ChoreCatalog.All, Monitor);
        messages = new ChoreMessages(helper.Translation);

        SpouseProfileAsset profileAsset = new(helper, Monitor, ModManifest);
        profiles = new SpouseProfileResolver(profileAsset.Name, Monitor);
        helper.Events.Content.AssetRequested += profileAsset.OnAssetRequested;

        helper.Events.GameLoop.GameLaunched += OnGameLaunched;
        helper.Events.GameLoop.DayStarted += OnDayStarted;
        helper.Events.GameLoop.OneSecondUpdateTicked += OnOneSecondUpdateTicked;
        helper.Events.GameLoop.ReturnedToTitle += OnReturnedToTitle;
        helper.ConsoleCommands.Add(RunCommandName, RunCommandHelp, OnRunCommand);
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        ConfigMenu menu = new(Helper, ModManifest, () => config, ResetConfig, SaveConfig);
        if (menu.TryRegister())
            Monitor.Log("Registered the config menu with Generic Mod Config Menu.", LogLevel.Trace);
    }

    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        if (runner is null || !Context.IsMainPlayer)
            return;

        Result<ChoreContext> context = ChoreContextFactory.Create(config);
        if (!context.IsSuccess || context.Value is null)
        {
            Monitor.Log($"No chores today: {context.Error}.", LogLevel.Trace);
            return;
        }

        SpouseProfile profile = ProfileFor(context.Value.Spouse);
        Report(runner.RunDay(context.Value, profile), context.Value, profile);
    }

    private void OnRunCommand(string command, string[] args)
    {
        if (runner is null)
            return;

        if (!Context.IsWorldReady || !Context.IsMainPlayer)
        {
            Monitor.Log("Load a save as the host first.", LogLevel.Info);
            return;
        }

        Result<IReadOnlyList<ChoreId>> selection = ParseSelection(args);
        if (!selection.IsSuccess || selection.Value is null)
        {
            Monitor.Log(selection.Error ?? RunCommandHelp, LogLevel.Info);
            return;
        }

        Result<ChoreContext> context = ChoreContextFactory.Create(config);
        if (!context.IsSuccess || context.Value is null)
        {
            Monitor.Log($"Can't run chores: {context.Error}.", LogLevel.Info);
            return;
        }

        IReadOnlyList<CompletedChore> completed = runner.RunForced(context.Value, selection.Value);
        Monitor.Log($"{completed.Count} of {selection.Value.Count} chores done.", LogLevel.Info);
        Report(completed, context.Value, ProfileFor(context.Value.Spouse));
    }

    private static Result<IReadOnlyList<ChoreId>> ParseSelection(string[] args)
    {
        if (args.Length == 0 || args[0].Equals(AllChoresArgument, StringComparison.OrdinalIgnoreCase))
            return Result<IReadOnlyList<ChoreId>>.Ok(Enum.GetValues<ChoreId>());

        if (Enum.TryParse(args[0], ignoreCase: true, out ChoreId id))
            return Result<IReadOnlyList<ChoreId>>.Ok(new[] { id });

        return Result<IReadOnlyList<ChoreId>>.Fail($"Unknown chore '{args[0]}'.\n\n{RunCommandHelp}");
    }

    private SpouseProfile ProfileFor(NPC spouse)
    {
        if (profiles is null)
            return SpouseProfile.Neutral;

        Result<SpouseProfile> profile = profiles.Resolve(spouse);
        if (profile.IsSuccess && profile.Value is not null)
            return profile.Value;

        Monitor.Log($"Using neutral preferences and default lines for {spouse.Name}: {profile.Error}.", LogLevel.Error);
        return SpouseProfile.Neutral;
    }

    private void Report(IReadOnlyList<CompletedChore> completed, ChoreContext context, SpouseProfile profile)
    {
        if (messages is null || completed.Count == 0)
            return;

        NPC spouse = context.Spouse;
        if (config.SpouseDialogue)
            spouse.CurrentDialogue.Push(new Dialogue(spouse, null, messages.DialogueFor(completed, profile, context.Random)));

        if (!config.ShowHudMessages)
            return;

        foreach (CompletedChore chore in completed)
            pendingHudMessages.Enqueue(messages.HudFor(chore, spouse));
    }

    private void OnOneSecondUpdateTicked(object? sender, OneSecondUpdateTickedEventArgs e)
    {
        if (pendingHudMessages.Count == 0 || !Context.IsPlayerFree)
            return;

        Game1.addHUDMessage(new HUDMessage(pendingHudMessages.Dequeue(), HUDMessage.newQuest_type));
    }

    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        pendingHudMessages.Clear();
    }

    private void ResetConfig()
    {
        config = new ModConfig();
    }

    private void SaveConfig()
    {
        Helper.WriteConfig(config);
    }
}
