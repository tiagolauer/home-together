using StardewValley;
using StardewValley.Locations;

namespace HomeTogether;

public static class ChoreContextFactory
{
    private const double DailyRandomSeed = 7312;
    private const long FarmhandSeedModulo = 1_000_003;

    public static Result<ChoreContext> Create(ModConfig config, Farmer farmer)
    {
        if (!farmer.isMarriedOrRoommates())
            return Result<ChoreContext>.Fail("the player is not married and has no roommate");

        NPC? spouse = farmer.getSpouse();
        if (spouse is null)
            return Result<ChoreContext>.Fail("the spouse is another player");

        int hearts = farmer.getFriendshipHeartLevelForNPC(spouse.Name);
        if (hearts < config.MinHearts)
            return Result<ChoreContext>.Fail($"{spouse.Name} has {hearts} hearts, below the minimum of {config.MinHearts}");

        if (spouse.currentLocation is not FarmHouse and not Farm)
            return Result<ChoreContext>.Fail($"{spouse.Name} is away ({spouse.currentLocation?.Name ?? "no location"})");

        return Result<ChoreContext>.Ok(new ChoreContext(farmer, spouse, Game1.getFarm(), Utility.CreateDaySaveRandom(DailyRandomSeed, SeedFor(farmer)), config));
    }

    private static double SeedFor(Farmer farmer) =>
        farmer.IsMainPlayer ? 0 : farmer.UniqueMultiplayerID % FarmhandSeedModulo;
}
