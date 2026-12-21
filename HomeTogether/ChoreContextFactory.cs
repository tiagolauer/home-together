using StardewValley;
using StardewValley.Locations;

namespace HomeTogether;

public static class ChoreContextFactory
{
    private const double DailyRandomSeed = 7312;

    public static Result<ChoreContext> Create(ModConfig config)
    {
        Farmer farmer = Game1.player;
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

        return Result<ChoreContext>.Ok(new ChoreContext(farmer, spouse, Game1.getFarm(), Utility.CreateDaySaveRandom(DailyRandomSeed), config));
    }
}
