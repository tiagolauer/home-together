using HomeTogether.Spouses;
using StardewValley;
using StardewValley.Locations;

namespace HomeTogether;

public static class ChoreContextFactory
{
    private const double DailyRandomSeed = 7312;
    private const long FarmhandSeedModulo = 1_000_003;
    private const string ReasonSeparator = "; ";

    public static Result<ChoreDay> Create(ModConfig config, Farmer farmer)
    {
        IReadOnlyList<NPC> spouses = SpouseRoster.CandidatesOf(farmer, config);
        if (spouses.Count == 0)
            return Result<ChoreDay>.Fail(farmer.isMarriedOrRoommates() ? "the spouse is another player" : "the player is not married and has no roommate");

        List<NPC> helpers = new();
        List<string> leftOut = new();
        foreach (NPC spouse in spouses)
        {
            string? reason = WhyLeftOut(config, farmer, spouse);
            if (reason is null)
                helpers.Add(spouse);
            else
                leftOut.Add(reason);
        }

        if (helpers.Count == 0)
            return Result<ChoreDay>.Fail(string.Join(ReasonSeparator, leftOut));

        return Result<ChoreDay>.Ok(new ChoreDay(farmer, helpers, leftOut, Game1.getFarm(), Utility.CreateDaySaveRandom(DailyRandomSeed, SeedFor(farmer)), config));
    }

    private static string? WhyLeftOut(ModConfig config, Farmer farmer, NPC spouse)
    {
        int hearts = farmer.getFriendshipHeartLevelForNPC(spouse.Name);
        if (hearts < config.MinHearts)
            return $"{spouse.Name} has {hearts} hearts, below the minimum of {config.MinHearts}";

        if (spouse.currentLocation is not FarmHouse and not Farm)
            return $"{spouse.Name} is away ({spouse.currentLocation?.Name ?? "no location"})";

        return null;
    }

    private static double SeedFor(Farmer farmer) =>
        farmer.IsMainPlayer ? 0 : farmer.UniqueMultiplayerID % FarmhandSeedModulo;
}
