using HomeTogether.Chores;
using HomeTogether.Integrations;
using HomeTogether.Requests;
using HomeTogether.Spouses;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.Menus;

namespace HomeTogether;

public sealed class ModEntry : Mod
{
    private const string RunCommandName = "hometogether_run";
    private const string RunCommandHelp = "Runs chores right now, ignoring chances and the daily limit.\n\nUsage: hometogether_run [all|<chore>]\nChores: WaterCrops, FeedAnimals, PetAnimals, FillPetBowl, WaterSlimes, RepairFences, MakeBreakfast, BirthdayGift, CollectAnimalProducts, ClearDebris, RefillCrabPots";
    private const string AllChoresArgument = "all";
    private const string AskCommandName = "hometogether_ask";
    private const string AskCommandHelp = "Opens the 'ask your spouse for help tomorrow' question right now.\n\nUsage: hometogether_ask";

    private readonly PerScreen<Queue<string>> pendingHudMessages = new(() => new Queue<string>());
    private readonly PerScreen<NPC?> pendingAsk = new();
    private ModConfig config = new();
    private ChoreRunner? runner;
    private ChoreMessages? messages;
    private SpouseProfileResolver? profiles;
    private ChoreRequestMenu? requestMenu;
    private SpouseDialogue? spouseDialogue;

    public override void Entry(IModHelper helper)
    {
        config = helper.ReadConfig<ModConfig>();
        runner = new ChoreRunner(ChoreCatalog.All, Monitor);
        messages = new ChoreMessages(helper.Translation);

        SpouseProfileAsset profileAsset = new(helper, Monitor, ModManifest);
        profiles = new SpouseProfileResolver(profileAsset.Name, Monitor);
        helper.Events.Content.AssetRequested += profileAsset.OnAssetRequested;
        spouseDialogue = new SpouseDialogue(ModManifest);
        helper.Events.Content.AssetRequested += spouseDialogue.OnAssetRequested;
        helper.Events.GameLoop.Saving += spouseDialogue.OnSaving;
        helper.Events.GameLoop.DayEnding += spouseDialogue.OnDayEnding;
        helper.Events.GameLoop.OneSecondUpdateTicked += spouseDialogue.OnOneSecondUpdateTicked;
        helper.Events.GameLoop.ReturnedToTitle += spouseDialogue.OnReturnedToTitle;
        helper.Events.Display.MenuChanged += spouseDialogue.OnMenuChanged;
        requestMenu = new ChoreRequestMenu(helper.Translation, Monitor, () => config, ProfileFor);

        helper.Events.GameLoop.GameLaunched += OnGameLaunched;
        helper.Events.GameLoop.DayStarted += OnDayStarted;
        helper.Events.GameLoop.OneSecondUpdateTicked += OnOneSecondUpdateTicked;
        helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
        helper.Events.GameLoop.ReturnedToTitle += OnReturnedToTitle;
        helper.Events.Display.MenuChanged += OnMenuChanged;
        helper.Events.Multiplayer.ModMessageReceived += OnModMessageReceived;
        helper.ConsoleCommands.Add(RunCommandName, RunCommandHelp, OnRunCommand);
        helper.ConsoleCommands.Add(AskCommandName, AskCommandHelp, OnAskCommand);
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

        foreach (Farmer farmer in Game1.getOnlineFarmers())
            RunDayFor(runner, farmer);
    }

    private void RunDayFor(ChoreRunner chores, Farmer farmer)
    {
        ChoreId? requested = ChoreRequestStore.RequestedToday(farmer);
        Result<ChoreContext> context = ChoreContextFactory.Create(config, farmer);
        if (!context.IsSuccess || context.Value is null)
        {
            Monitor.Log($"No chores today for {farmer.Name}: {context.Error}.", LogLevel.Trace);
            CarryOverRequest(farmer, requested);
            return;
        }

        SpouseProfile profile = ProfileFor(context.Value.Spouse);
        if (requested is not null)
            Monitor.Log($"{context.Value.Spouse.Name} starts with the requested chore {requested}.", LogLevel.Trace);

        IReadOnlyList<CompletedChore> completed = chores.RunDay(context.Value, profile, requested);
        if (farmer.IsMainPlayer)
            Report(completed, context.Value.Spouse, profile, context.Value.Random);
        else
            SendReport(completed, farmer);
    }

    private void CarryOverRequest(Farmer farmer, ChoreId? requested)
    {
        if (requested is null)
            return;

        ChoreRequestStore.SaveForTomorrow(farmer, requested.Value);
        Monitor.Log($"Kept {farmer.Name}'s request for {requested} until tomorrow.", LogLevel.Trace);
    }

    private void SendReport(IReadOnlyList<CompletedChore> completed, Farmer farmhand)
    {
        if (completed.Count == 0)
            return;

        ChoreReportMessage message = new()
        {
            Chores = completed.Select(chore => new ReportedChore { Id = chore.Id, Tokens = new Dictionary<string, string>(chore.Result.Tokens) }).ToList()
        };

        Helper.Multiplayer.SendMessage(message, ChoreReportMessage.Type, new[] { ModManifest.UniqueID }, new[] { farmhand.UniqueMultiplayerID });
    }

    private void OnModMessageReceived(object? sender, ModMessageReceivedEventArgs e)
    {
        if (e.FromModID != ModManifest.UniqueID || e.Type != ChoreReportMessage.Type || e.FromPlayerID != Game1.MasterPlayer.UniqueMultiplayerID)
            return;

        NPC? spouse = Game1.player.getSpouse();
        if (spouse is null)
            return;

        List<CompletedChore> completed = e.ReadAs<ChoreReportMessage>().Chores
            .Select(chore => new CompletedChore(chore.Id, ChoreResult.Done("reported by the host", LocalizeTokens(chore.Tokens))))
            .ToList();

        Report(completed, spouse, ProfileFor(spouse), Game1.random);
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

        Result<ChoreContext> context = ChoreContextFactory.Create(config, Game1.player);
        if (!context.IsSuccess || context.Value is null)
        {
            Monitor.Log($"Can't run chores: {context.Error}.", LogLevel.Info);
            return;
        }

        IReadOnlyList<CompletedChore> completed = runner.RunForced(context.Value, selection.Value);
        Monitor.Log($"{completed.Count} of {selection.Value.Count} chores done.", LogLevel.Info);
        Report(completed, context.Value.Spouse, ProfileFor(context.Value.Spouse), context.Value.Random);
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

    private static Dictionary<string, string> LocalizeTokens(Dictionary<string, string> tokens)
    {
        if (tokens.TryGetValue(MakeBreakfastChore.DishItemIdToken, out string? itemId))
            tokens[MakeBreakfastChore.DishToken] = ItemRegistry.GetDataOrErrorItem(itemId).DisplayName;

        return tokens;
    }

    private void Report(IReadOnlyList<CompletedChore> completed, NPC spouse, SpouseProfile profile, Random random)
    {
        if (messages is null || spouseDialogue is null || completed.Count == 0)
            return;

        if (config.SpouseDialogue)
            spouseDialogue.SayFirst(Game1.player, spouse, messages.DialogueFor(completed, profile, random));

        if (!config.ShowHudMessages)
            return;

        foreach (CompletedChore chore in completed)
            pendingHudMessages.Value.Enqueue(messages.HudFor(chore, spouse));
    }

    private void OnMenuChanged(object? sender, MenuChangedEventArgs e)
    {
        if (!config.AllowRequests || !Context.IsWorldReady || Game1.eventUp || e.NewMenu is not null)
            return;

        if (e.OldMenu is not DialogueBox { characterDialogue.speaker: NPC speaker })
            return;

        NPC? spouse = Game1.player.getSpouse();
        if (spouse is null || speaker != spouse || ChoreRequestStore.AskedToday(Game1.player))
            return;

        if (Game1.player.getFriendshipHeartLevelForNPC(spouse.Name) < config.MinHearts)
            return;

        pendingAsk.Value = spouse;
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (pendingAsk.Value is null || requestMenu is null || !Context.IsPlayerFree || Game1.eventUp)
            return;

        NPC spouse = pendingAsk.Value;
        pendingAsk.Value = null;
        requestMenu.Open(spouse);
    }

    private void OnAskCommand(string command, string[] args)
    {
        if (requestMenu is null)
            return;

        NPC? spouse = Context.IsWorldReady ? Game1.player.getSpouse() : null;
        if (spouse is null)
        {
            Monitor.Log("Load a save where your player is married to an NPC first.", LogLevel.Info);
            return;
        }

        requestMenu.Open(spouse);
    }

    private void OnOneSecondUpdateTicked(object? sender, OneSecondUpdateTickedEventArgs e)
    {
        if (pendingHudMessages.Value.Count == 0 || !Context.IsPlayerFree)
            return;

        Game1.addHUDMessage(new HUDMessage(pendingHudMessages.Value.Dequeue(), HUDMessage.newQuest_type));
    }

    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        pendingHudMessages.Value.Clear();
        pendingAsk.Value = null;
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
