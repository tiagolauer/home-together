using StardewValley;

namespace HomeTogether.Chores;

public sealed class RepairFencesChore : IChore
{
    public ChoreId Id => ChoreId.RepairFences;

    public ChoreResult TryPerform(ChoreContext context)
    {
        List<Fence> damaged = context.Farm.objects.Values
            .OfType<Fence>()
            .Where(fence => fence.health.Value < fence.maxHealth.Value)
            .ToList();

        if (damaged.Count == 0)
            return ChoreResult.Skipped("no damaged fences");

        foreach (Fence fence in damaged)
            fence.repair();

        return ChoreResult.Done($"repaired {damaged.Count} fences");
    }
}
