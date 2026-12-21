using HomeTogether.Spouses;
using StardewModdingAPI;

namespace HomeTogether;

public sealed class ChoreRunner
{
    private const double MinChance = 0;
    private const double MaxChance = 1;

    private readonly IReadOnlyList<IChore> chores;
    private readonly IMonitor monitor;

    public ChoreRunner(IReadOnlyList<IChore> chores, IMonitor monitor)
    {
        this.chores = chores;
        this.monitor = monitor;
    }

    public IReadOnlyList<CompletedChore> RunDay(ChoreContext context, SpouseProfile profile, ChoreId? requested)
    {
        List<CompletedChore> completed = new();

        IChore? requestedChore = chores.FirstOrDefault(chore => chore.Id == requested);
        if (requestedChore is not null)
        {
            ChoreResult result = Execute(requestedChore, context);
            if (result.Outcome == ChoreOutcome.Done)
                completed.Add(new CompletedChore(requestedChore.Id, result));
        }

        foreach (IChore chore in Shuffle(chores.Where(chore => chore != requestedChore).ToList(), context.Random))
        {
            if (completed.Count >= context.Config.MaxChoresPerDay)
                break;

            ChoreSettings settings = context.Config.SettingsFor(chore.Id);
            if (!settings.Enabled)
                continue;

            if (context.Random.NextDouble() >= ChanceFor(chore.Id, settings, context.Config, profile))
                continue;

            ChoreResult result = Execute(chore, context);
            if (result.Outcome == ChoreOutcome.Done)
                completed.Add(new CompletedChore(chore.Id, result));
        }

        return completed;
    }

    public IReadOnlyList<CompletedChore> RunForced(ChoreContext context, IEnumerable<ChoreId> selected)
    {
        List<CompletedChore> completed = new();

        foreach (IChore chore in chores.Where(chore => selected.Contains(chore.Id)))
        {
            ChoreResult result = Execute(chore, context);
            if (result.Outcome == ChoreOutcome.Done)
                completed.Add(new CompletedChore(chore.Id, result));
        }

        return completed;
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
        monitor.Log($"{chore.Id}: {result.Outcome} ({result.Detail})", LogLevelFor(result.Outcome));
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

public sealed record CompletedChore(ChoreId Id, ChoreResult Result);
