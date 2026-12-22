using HomeTogether.Spouses;
using StardewModdingAPI;
using StardewValley;

namespace HomeTogether;

public sealed class ChoreRunner
{
    private const double MinChance = 0;
    private const double MaxChance = 1;
    private const int SingleHelper = 1;

    private readonly IReadOnlyList<IChore> chores;
    private readonly IMonitor monitor;

    public ChoreRunner(IReadOnlyList<IChore> chores, IMonitor monitor)
    {
        this.chores = chores;
        this.monitor = monitor;
    }

    public IReadOnlyList<CompletedChore> RunDay(ChoreDay day, IReadOnlyList<ChoreHelper> helpers, AssignedRequest? request)
    {
        List<CompletedChore> completed = new();
        if (day.Config.MaxChoresPerDay <= 0)
            return completed;

        IChore? requestedChore = request is null ? null : chores.FirstOrDefault(chore => chore.Id == request.Chore);
        if (request is not null && requestedChore is not null)
            Run(requestedChore, day.For(request.Helper.Spouse), completed);

        foreach (IChore chore in Shuffle(chores.Where(chore => chore != requestedChore).ToList(), day.Random))
        {
            if (completed.Count >= day.Config.MaxChoresPerDay)
                break;

            ChoreSettings settings = day.Config.SettingsFor(chore.Id);
            if (!settings.Enabled)
                continue;

            ChoreHelper? helper = PickHelper(chore, helpers, day);
            if (helper is null)
                continue;

            if (day.Random.NextDouble() >= ChanceFor(chore.Id, settings, day.Config, helper.Profile))
                continue;

            Run(chore, day.For(helper.Spouse), completed);
        }

        return completed;
    }

    public IReadOnlyList<CompletedChore> RunForced(ChoreContext context, IEnumerable<ChoreId> selected)
    {
        List<CompletedChore> completed = new();

        foreach (IChore chore in chores.Where(chore => selected.Contains(chore.Id)))
            Run(chore, context, completed);

        return completed;
    }

    private static ChoreHelper? PickHelper(IChore chore, IReadOnlyList<ChoreHelper> helpers, ChoreDay day)
    {
        if (helpers.Count == SingleHelper)
            return helpers[0];

        List<ChoreHelper> able = helpers.Where(helper => chore.CanBeDoneBy(helper.Spouse)).ToList();
        if (able.Count <= SingleHelper)
            return able.FirstOrDefault();

        return day.Config.SpousePreferences ? PickByWeight(able, chore.Id, day.Random) : able[day.Random.Next(able.Count)];
    }

    private static ChoreHelper PickByWeight(IReadOnlyList<ChoreHelper> able, ChoreId id, Random random)
    {
        double total = able.Sum(helper => helper.Profile.WeightFor(id));
        if (total <= MinChance)
            return able[random.Next(able.Count)];

        double roll = random.NextDouble() * total;
        foreach (ChoreHelper helper in able)
        {
            roll -= helper.Profile.WeightFor(id);
            if (roll < MinChance)
                return helper;
        }

        return able[^1];
    }

    private void Run(IChore chore, ChoreContext context, List<CompletedChore> completed)
    {
        ChoreResult result = Execute(chore, context);
        if (result.Outcome == ChoreOutcome.Done)
            completed.Add(new CompletedChore(chore.Id, result, context.Spouse));
    }

    private static double ChanceFor(ChoreId id, ChoreSettings settings, ModConfig config, SpouseProfile profile)
    {
        if (!config.SpousePreferences)
            return settings.DailyChance;

        return Math.Clamp(settings.DailyChance * profile.WeightFor(id), MinChance, MaxChance);
    }

    private ChoreResult Execute(IChore chore, ChoreContext context)
    {
        ChoreResult result = Perform(chore, context);
        monitor.Log($"{chore.Id}: {result.Outcome} by {context.Spouse.Name} ({result.Detail})", LogLevelFor(result.Outcome));
        return result;
    }

    private ChoreResult Perform(IChore chore, ChoreContext context)
    {
        try
        {
            return chore.TryPerform(context);
        }
        catch (Exception exception)
        {
            monitor.Log($"{chore.Id} threw an exception:\n{exception}", LogLevel.Error);
            return ChoreResult.Failed(exception.Message);
        }
    }

    private static LogLevel LogLevelFor(ChoreOutcome outcome) => outcome switch
    {
        ChoreOutcome.Done => LogLevel.Debug,
        ChoreOutcome.Skipped => LogLevel.Trace,
        _ => LogLevel.Warn
    };

    private static List<IChore> Shuffle(IReadOnlyList<IChore> source, Random random)
    {
        List<IChore> shuffled = source.ToList();
        for (int index = shuffled.Count - 1; index > 0; index--)
        {
            int swapIndex = random.Next(index + 1);
            (shuffled[index], shuffled[swapIndex]) = (shuffled[swapIndex], shuffled[index]);
        }

        return shuffled;
    }
}

public sealed record CompletedChore(ChoreId Id, ChoreResult Result, NPC Spouse);

public sealed record AssignedRequest(ChoreId Chore, ChoreHelper Helper);
