using StardewValley;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;

namespace HomeTogether.Chores;

public sealed class WaterCropsChore : IChore
{
    private const string GreenhouseName = "Greenhouse";

    public ChoreId Id => ChoreId.WaterCrops;

    public ChoreResult TryPerform(ChoreContext context)
    {
        int watered = CropLocations(context).Sum(WaterLocation);

        return watered == 0
            ? ChoreResult.Skipped("no dry crops at the farm, greenhouse or farmhouse")
            : ChoreResult.Done($"watered {watered} tiles");
    }

    private static IEnumerable<GameLocation> CropLocations(ChoreContext context)
    {
        yield return context.Farm;

        GameLocation? greenhouse = Game1.getLocationFromName(GreenhouseName);
        if (greenhouse is not null)
            yield return greenhouse;

        yield return Utility.getHomeOfFarmer(context.Farmer);
    }

    private static int WaterLocation(GameLocation location)
    {
        if (location.IsOutdoors && Game1.IsRainingHere(location))
            return 0;

        IEnumerable<HoeDirt> groundSoil = location.terrainFeatures.Values.OfType<HoeDirt>();
        IEnumerable<HoeDirt> potSoil = location.objects.Values
            .OfType<IndoorPot>()
            .Select(pot => pot.hoeDirt.Value)
            .OfType<HoeDirt>();

        int watered = 0;
        foreach (HoeDirt dirt in groundSoil.Concat(potSoil))
        {
            if (dirt.crop is null || dirt.state.Value != HoeDirt.dry)
                continue;

            dirt.state.Value = HoeDirt.watered;
            watered++;
        }

        return watered;
    }
}
