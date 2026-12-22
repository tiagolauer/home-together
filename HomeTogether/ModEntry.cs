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
    private const string AskCommandHelp = "Opens the 'ask your spouse for help tomorrow' question right now.\n\nUsage: hometogether_ask [<spouse>]\nWithout a name, asks your main spouse.";
    private const string NameSeparator = ", ";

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
        foreach (string name in config.UnknownChoreNames())
            Monitor.Log($"config.json mentions unknown chore '{name}'; it is ignored. Known chores: {string.Join(NameSeparator, Enum.GetNames<ChoreId>())}.", LogLevel.Warn);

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
        SavedRequest? saved = ChoreRequestStore.RequestedToday(farmer);
        Result<ChoreDay> day = ChoreContextFactory.Create(config, farmer);
        if (!day.IsSuccess || day.Value is null)
        {
            Monitor.Log($"No chores today for {farmer.Name}: {day.Error}.", LogLevel.Trace);
            CarryOverRequest(farmer, saved);
            return;
        }

        List<ChoreHelper> helpers = day.Value.Helpers.Select(spouse => new ChoreHelper(spouse, ProfileFor(spouse))).ToList();
        LogHelpers(day.Value);

        IReadOnlyList<CompletedChore> completed = chores.RunDay(day.Value, helpers, AssignRequest(farmer, saved, helpers));
        if (farmer.IsMainPlayer)
            Report(completed, day.Value.Random);
        else
            SendReport(completed, farmer);
    }

    private void LogHelpers(ChoreDay day)
    {
        string helpers = string.Join(NameSeparator, day.Helpers.Select(spouse => spouse.Name));
        string leftOut = day.LeftOut.Count == 0 ? string.Empty : $" Left out: {string.Join(NameSeparator, day.LeftOut)}.";
        Monitor.Log($"Helping {day.Farmer.Name} today: {helpers}.{leftOut}", LogLevel.Trace);
    }

    private AssignedRequest? AssignRequest(Farmer farmer, SavedRequest? saved, IReadOnlyList<ChoreHelper> helpers)
    {
        if (saved is null)
            return null;

        string? asked = AskedSpouseOf(farmer, saved);
        ChoreHelper? helper = helpers.FirstOrDefault(candidate => candidate.Spouse.Name == asked);
        if (helper is not null)
        {
            Monitor.Log($"{helper.Spouse.Name} starts with the requested chore {saved.Chore}.", LogLevel.Trace);
            return new AssignedRequest(saved.Chore, helper);
        }

        CarryOverRequest(farmer, saved);
        return null;
    }

    private static string? AskedSpouseOf(Farmer farmer, SavedRequest saved) =>
        saved.SpouseName ?? SpouseRoster.MainSpouseOf(farmer)?.Name;

    private void CarryOverRequest(Farmer farmer, SavedRequest? saved)
    {
        if (saved is null)
            return;

        string? asked = AskedSpouseOf(farmer, saved);
        if (asked is null || SpouseRoster.CandidateNamed(farmer, config, asked) is null)
        {
            Monitor.Log($"Dropped {farmer.Name}'s request for {saved.Chore}: {asked ?? "nobody"} can no longer help.", LogLevel.Trace);
            return;
        }

        ChoreRequestStore.SaveForTomorrow(farmer, saved);
        Monitor.Log($"Kept {farmer.Name}'s request for {saved.Chore} until tomorrow.", LogLevel.Trace);
    }

    private void SendReport(IReadOnlyList<CompletedChore> completed, Farmer farmhand)
    {
        if (completed.Count == 0)
            return;

        ChoreReportMessage message = new()
        {
            Chores = completed.Select(chore => new ReportedChore { Id = chore.Id, Tokens = new Dictionary<string, string>(chore.Result.Tokens), Spouse = chore.Spouse.Name }).ToList()
        };

        Helper.Multiplayer.SendMessage(message, ChoreReportMessage.Type, new[] { ModManifest.UniqueID }, new[] { farmhand.UniqueMultiplayerID });
    }

    private void OnModMessageReceived(object? sender, ModMessageReceivedEventArgs e)
    {
        if (e.FromModID != ModManifest.UniqueID || e.Type != ChoreReportMessage.Type || e.FromPlayerID != Game1.MasterPlayer.UniqueMultiplayerID)
            return;

        IReadOnlyList<NPC> spouses = SpouseRoster.SpousesOf(Game1.player);
        if (spouses.Count == 0)
            return;

        List<CompletedChore> completed = e.ReadAs<ChoreReportMessage>().Chores
            .Select(chore => new CompletedChore(chore.Id, ChoreResult.Done("reported by the host", LocalizeTokens(chore.Tokens)), spouses.FirstOrDefault(spouse => spouse.Name == chore.Spouse) ?? spouses[0]))
            .ToList();

        Report(completed, Game1.random);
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

        Result<ChoreDay> day = ChoreContextFactory.Create(config, Game1.player);
        if (!day.IsSuccess || day.Value is null)
        {
            Monitor.Log($"Can't run chores: {day.Error}.", LogLevel.Info);
            return;
        }

        IReadOnlyList<CompletedChore> completed = runner.RunForced(day.Value.For(day.Value.Helpers[0]), selection.Value);
        Monitor.Log($"{completed.Count} of {selection.Value.Count} chores done by {day.Value.Helpers[0].Name}.", LogLevel.Info);
        Report(completed, day.Value.Random);
    }

    private static Result<IReadOnlyList<ChoreId>> ParseSelection(string[] args)
    {
        if (args.Length == 0 || args[0].Equals(AllChoresArgument, StringComparison.OrdinalIgnoreCase))
            return Result<IReadOnlyList<ChoreId>>.Ok(Enum.GetValues<ChoreId>());

        if (Enum.TryParse(args[0], ignoreCase: true, out ChoreId id) && Enum.IsDefined(id))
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

    private void Report(IReadOnlyList<CompletedChore> completed, Random random)
    {
        if (messages is null || spouseDialogue is null || completed.Count == 0)
            return;

        if (config.SpouseDialogue)
        {
            foreach (IGrouping<NPC, CompletedChore> bySpouse in completed.GroupBy(chore => chore.Spouse))
                spouseDialogue.SayFirst(Game1.player, bySpouse.Key, messages.DialogueFor(bySpouse.ToList(), ProfileFor(bySpouse.Key), random));
        }

        if (!config.ShowHudMessages)
            return;

        foreach (CompletedChore chore in completed)
            pendingHudMessages.Value.Enqueue(messages.HudFor(chore, chore.Spouse));
    }

    private void OnMenuChanged(object? sender, MenuChangedEventArgs e)
    {
        if (!config.AllowRequests || !Context.IsWorldReady || Game1.eventUp || e.NewMenu is not null)
            return;

        if (e.OldMenu is not DialogueBox { characterDialogue.speaker: NPC speaker })
            return;

        NPC? spouse = SpouseRoster.CandidateNamed(Game1.player, config, speaker.Name);
        if (spouse is null || ChoreRequestStore.DoneAskingToday(Game1.player) || ChoreRequestStore.AskedToday(Game1.player, spouse))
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

        if (!Context.IsWorldReady)
        {
            Monitor.Log("Load a save where your player is married to an NPC first.", LogLevel.Info);
            return;
        }

        NPC? spouse = args.Length > 0 ? SpouseRoster.CandidateNamed(Game1.player, config, args[0]) : SpouseRoster.MainSpouseOf(Game1.player);
        if (spouse is null)
        {
            string known = string.Join(NameSeparator, SpouseRoster.CandidatesOf(Game1.player, config).Select(candidate => candidate.Name));
            Monitor.Log(known.Length == 0 ? "Load a save where your player is married to an NPC first." : $"Unknown spouse. Your spouses: {known}.", LogLevel.Info);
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
