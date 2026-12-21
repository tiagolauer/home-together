using StardewValley;

namespace HomeTogether.Chores;

public sealed class WaterSlimesChore : IChore
{
    public ChoreId Id => ChoreId.WaterSlimes;

    public ChoreResult TryPerform(ChoreContext context)
    {
        int filled = 0;
        foreach (SlimeHutch hutch in context.Farm.buildings.Select(building => building.GetIndoors()).OfType<SlimeHutch>())
        {
            for (int spot = 0; spot < hutch.waterSpots.Count; spot++)
            {
                if (hutch.waterSpots[spot])
                    continue;

                hutch.waterSpots[spot] = true;
                filled++;
            }
        }

        return filled == 0
            ? ChoreResult.Skipped("no empty slime water spots")
            : ChoreResult.Done($"filled {filled} water spots");
    }
}
