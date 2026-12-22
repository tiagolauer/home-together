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

        List<HoeDirt> drySoil = location.terrainFeatures.Values.OfType<HoeDirt>().Where(IsThirsty).ToList();
        foreach (HoeDirt dirt in drySoil)
            dirt.state.Value = HoeDirt.watered;

        List<IndoorPot> dryPots = location.objects.Values.OfType<IndoorPot>().Where(pot => IsThirsty(pot.hoeDirt.Value)).ToList();
        foreach (IndoorPot pot in dryPots)
            pot.Water();

        return drySoil.Count + dryPots.Count;
    }

    private static bool IsThirsty(HoeDirt? dirt) =>
        dirt?.crop is { dead.Value: false } && dirt.state.Value == HoeDirt.dry && dirt.needsWatering();
}
