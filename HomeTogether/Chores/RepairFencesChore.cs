using StardewValley;

namespace HomeTogether.Chores;

public sealed class RepairFencesChore : IChore
{
    private const float WornHealthFraction = 0.5f;

    public ChoreId Id => ChoreId.RepairFences;

    public ChoreResult TryPerform(ChoreContext context)
    {
        List<Fence> worn = context.Farm.objects.Values
            .OfType<Fence>()
            .Where(fence => fence.health.Value < fence.maxHealth.Value * WornHealthFraction)
            .ToList();

        if (worn.Count == 0)
            return ChoreResult.Skipped("no worn fences");

        foreach (Fence fence in worn)
            fence.repair();

        return ChoreResult.Done($"repaired {worn.Count} fences");
    }
}
