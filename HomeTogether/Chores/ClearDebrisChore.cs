using Microsoft.Xna.Framework;
using SObject = StardewValley.Object;

namespace HomeTogether.Chores;

public sealed class ClearDebrisChore : IChore
{
    private const string CountToken = "count";

    private static readonly HashSet<string> FarmStoneQualifiedIds = new() { "(O)343", "(O)450" };

    public ChoreId Id => ChoreId.ClearDebris;

    public ChoreResult TryPerform(ChoreContext context)
    {
        if (context.Config.DebrisPerDay <= 0)
            return ChoreResult.Skipped("the debris limit is 0");

        List<Vector2> debris = context.Farm.objects.Pairs
            .Where(pair => IsDebris(pair.Value))
            .Select(pair => pair.Key)
            .OrderBy(_ => context.Random.Next())
            .Take(context.Config.DebrisPerDay)
            .ToList();

        if (debris.Count == 0)
            return ChoreResult.Skipped("no weeds, stones or twigs on the farm");

        foreach (Vector2 tile in debris)
            context.Farm.objects.Remove(tile);

        return ChoreResult.Done(
            $"cleared {debris.Count} weeds, stones or twigs",
            new Dictionary<string, string> { [CountToken] = debris.Count.ToString() });
    }

    private static bool IsDebris(SObject item) =>
        item.IsWeeds() || item.IsTwig() || FarmStoneQualifiedIds.Contains(item.QualifiedItemId);
}
