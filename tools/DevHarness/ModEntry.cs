using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Locations;
using StardewValley.Menus;

namespace HomeTogether.DevHarness;

public sealed class ModEntry : Mod
{
    private const string DefaultSpouse = "Abigail";
    private const string BirthdayNpc = "Lewis";
    private const int DayBeforeBirthday = 6;
    private const string AwayLocation = "Town";
    private const string StartSleepMethod = "startSleep";
    private const int SleepDelayMs = 1500;
    private const int TalkDelayMs = 1500;
    private const string RequestedChoreKey = "Alaska.HomeTogether/RequestedChore";
    private const string RequestedForDayKey = "Alaska.HomeTogether/RequestedForDay";
    private const string RequestedSpouseKey = "Alaska.HomeTogether/RequestedSpouse";
    private const int SpouseArgument = 0;
    private const int RequestSpouseArgument = 1;
    private static readonly Vector2 AwayTile = new(30, 60);

    private FarmSnapshot? before;
    private bool sleptWithHarness;
    private CommandFile? commandFile;
    private HomeTogetherBridge? bridge;
    private FarmSetup? setup;

    public override void Entry(IModHelper helper)
    {
        bridge = new HomeTogetherBridge(helper, Monitor);
        setup = new FarmSetup(Monitor);

        helper.Events.GameLoop.DayStarted += OnDayStartedEarly;
        helper.Events.GameLoop.DayStarted += OnDayStartedLate;
        helper.Events.GameLoop.OneSecondUpdateTicked += OnOneSecondUpdateTicked;

        Dictionary<string, Action<string, string[]>> handlers = new()
        {
            ["htdev_setup"] = OnSetup,
            ["htdev_dirty"] = OnDirty,
            ["htdev_check"] = OnCheck,
            ["htdev_newday"] = OnNewDay,
            ["htdev_report"] = OnReport,
            ["htdev_away"] = OnAway,
            ["htdev_home"] = OnHome,
            ["htdev_talk"] = OnTalk,
            ["htdev_say"] = OnSay,
            ["htdev_request"] = OnRequest,
            ["htdev_daystart"] = OnDayStart,
            ["htdev_marry"] = OnMarry,
            ["htdev_spouses"] = OnSpouses
        };

        foreach ((string name, Action<string, string[]> handler) in handlers)
            helper.ConsoleCommands.Add(name, "Home Together test command.", handler);

        commandFile = new CommandFile(helper, Monitor, bridge, handlers);
    }

    [EventPriority(EventPriority.High + 1)]
    private void OnDayStartedEarly(object? sender, DayStartedEventArgs e)
    {
        if (sleptWithHarness)
        {
            sleptWithHarness = false;
            FarmSetup.DryWaterSpots();
        }

        before = FarmSnapshot.Take(BirthdayNpc);
        Monitor.Log($"BEFORE {before}", LogLevel.Info);
    }

    [EventPriority(EventPriority.Low - 1)]
    private void OnDayStartedLate(object? sender, DayStartedEventArgs e)
    {
        if (before is null)
            return;

        Compare(before, "day start");
        LogSpouses();
    }

    private void LogSpouses()
    {
        foreach (NPC spouse in HarnessSpouses.Of(Game1.player))
            Monitor.Log($"SPOUSE {HarnessSpouses.Describe(spouse)}", LogLevel.Info);
    }

    private void OnSpouses(string command, string[] args)
    {
        if (Context.IsWorldReady)
            LogSpouses();
    }

    private void OnMarry(string command, string[] args)
    {
        if (!Context.IsWorldReady || args.Length == 0)
        {
            Monitor.Log("Usage: htdev_marry <npc>  (adds a married spouse; the main spouse stays the same)", LogLevel.Info);
            return;
        }

        FarmSetup.AddSpouse(Game1.player, args[0]);
        Monitor.Log($"{args[0]} is now also married to {Game1.player.Name}. Main spouse: {Game1.player.spouse}.", LogLevel.Info);
    }

    private void OnOneSecondUpdateTicked(object? sender, OneSecondUpdateTickedEventArgs e)
    {
        commandFile?.Poll();
    }

    private void OnSetup(string command, string[] args)
    {
        if (!Context.IsWorldReady || setup is null)
            return;

        setup.Run(args.Length > 0 ? args[0] : DefaultSpouse, BirthdayNpc, DayBeforeBirthday);
    }

    private void OnDirty(string command, string[] args)
    {
        if (!Context.IsWorldReady || setup is null)
            return;

        setup.Dirty(BirthdayNpc);
    }

    private void OnCheck(string command, string[] args)
    {
        if (!Context.IsWorldReady || setup is null || bridge is null)
            return;

        setup.Dirty(BirthdayNpc);
        FarmSnapshot start = FarmSnapshot.Take(BirthdayNpc);
        Monitor.Log($"BEFORE {start}", LogLevel.Info);

        if (bridge.TryRun(args.Length > 0 ? args : new[] { "all" }))
            Compare(start, "forced run");
    }

    private void Compare(FarmSnapshot start, string label)
    {
        FarmSnapshot end = FarmSnapshot.Take(BirthdayNpc);
        Monitor.Log($"AFTER  {end}", LogLevel.Info);
        Monitor.Log($"Results ({label}):", LogLevel.Info);

        foreach (string line in SnapshotComparison.Describe(start, end))
            Monitor.Log(line, LogLevel.Info);
    }

    private void OnNewDay(string command, string[] args)
    {
        if (!Context.IsWorldReady)
            return;

        CloseDialogue();
        FarmHouse home = Utility.getHomeOfFarmer(Game1.player);
        Point bed = home.GetPlayerBedSpot();
        Game1.warpFarmer(home.NameOrUniqueName, bed.X, bed.Y, false);
        sleptWithHarness = true;
        DelayedAction.functionAfterDelay(GoToSleep, SleepDelayMs);
    }

    private static void CloseDialogue()
    {
        if (Game1.activeClickableMenu is DialogueBox box)
            box.closeDialogue();

        Game1.exitActiveMenu();
        Game1.dialogueUp = false;
        Game1.currentSpeaker = null;
    }

    private void GoToSleep()
    {
        Game1.player.isInBed.Value = true;
        Helper.Reflection.GetMethod(Game1.currentLocation, StartSleepMethod).Invoke();
    }

    private void OnDayStart(string command, string[] args)
    {
        if (!Context.IsWorldReady || !Context.IsMainPlayer || bridge is null)
            return;

        if (bridge.TryStartDay())
            Monitor.Log("Ran Home Together's day start for every online farmer.", LogLevel.Info);
    }

    private void OnReport(string command, string[] args)
    {
        if (!Context.IsWorldReady)
            return;

        Monitor.Log(FarmSnapshot.Take(BirthdayNpc).ToString(), LogLevel.Info);
    }

    private void OnAway(string command, string[] args)
    {
        NPC? spouse = Context.IsWorldReady ? HarnessSpouses.Pick(Game1.player, args, SpouseArgument) : null;
        if (spouse is null)
            return;

        Game1.warpCharacter(spouse, AwayLocation, AwayTile);
        Monitor.Log($"{spouse.Name} is now in {spouse.currentLocation?.Name}.", LogLevel.Info);
    }

    private void OnHome(string command, string[] args)
    {
        NPC? spouse = Context.IsWorldReady ? HarnessSpouses.Pick(Game1.player, args, SpouseArgument) : null;
        if (spouse is null)
            return;

        FarmHouse home = Utility.getHomeOfFarmer(Game1.player);
        Point kitchen = home.getKitchenStandingSpot();
        Game1.warpCharacter(spouse, home, new Vector2(kitchen.X, kitchen.Y));
        Monitor.Log($"{spouse.Name} is now in {spouse.currentLocation?.Name}.", LogLevel.Info);
    }

    private void OnSay(string command, string[] args)
    {
        NPC? spouse = Context.IsWorldReady ? HarnessSpouses.Pick(Game1.player, args, SpouseArgument) : null;
        if (spouse?.currentLocation is null || (spouse.CurrentDialogue.Count == 0 && spouse.currentMarriageDialogue.Count == 0))
        {
            Monitor.Log("The spouse has nothing queued to say.", LogLevel.Info);
            return;
        }

        spouse.checkAction(Game1.player, spouse.currentLocation);
    }

    private void OnRequest(string command, string[] args)
    {
        if (!Context.IsWorldReady || args.Length == 0)
        {
            Monitor.Log("Usage: htdev_request <chore> [spouse]  (without a spouse, stores it the 2.1 way, which belongs to the main spouse)", LogLevel.Info);
            return;
        }

        Game1.player.modData[RequestedChoreKey] = args[0];
        Game1.player.modData[RequestedForDayKey] = (Game1.Date.TotalDays + 1).ToString();
        if (args.Length > RequestSpouseArgument)
            Game1.player.modData[RequestedSpouseKey] = args[RequestSpouseArgument];
        else
            Game1.player.modData.Remove(RequestedSpouseKey);

        Monitor.Log($"Stored a request for {args[0]} tomorrow{(args.Length > RequestSpouseArgument ? $" asked to {args[RequestSpouseArgument]}" : string.Empty)}. Run htdev_newday next.", LogLevel.Info);
    }

    private void OnTalk(string command, string[] args)
    {
        NPC? spouse = Context.IsWorldReady ? HarnessSpouses.Pick(Game1.player, args, SpouseArgument) : null;
        if (spouse?.currentLocation is null)
            return;

        GameLocation location = spouse.currentLocation;
        Game1.warpFarmer(location.NameOrUniqueName, spouse.TilePoint.X, spouse.TilePoint.Y + 1, false);
        DelayedAction.functionAfterDelay(() => spouse.checkAction(Game1.player, location), TalkDelayMs);
    }
}
