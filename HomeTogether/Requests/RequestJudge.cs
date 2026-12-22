using HomeTogether.Spouses;
using StardewValley;

namespace HomeTogether.Requests;

public static class RequestJudge
{
    private const double BaseChance = 0.6;
    private const double ChancePerHeartAboveMinimum = 0.05;
    private const double GiftTodayBonus = 0.15;
    private const double MaxPreferenceFactor = 1.5;
    private const double MinChance = 0;
    private const double MaxChance = 0.95;
    private const int RandomSeed = 4813;
    private const int MainSpouseSeed = 0;
    private const uint HashOffset = 2166136261;
    private const uint HashPrime = 16777619;
    private const int SpouseSeedModulo = 1_000_003;

    public static bool Accepts(Farmer farmer, NPC spouse, ChoreId id, SpouseProfile profile, ModConfig config)
    {
        Random random = Utility.CreateDaySaveRandom(RandomSeed + (int)id, SpouseSeed(farmer, spouse));
        return random.NextDouble() < AcceptChance(farmer, spouse, id, profile, config);
    }

    private static int SpouseSeed(Farmer farmer, NPC spouse)
    {
        if (SpouseRoster.IsMainSpouse(farmer, spouse))
            return MainSpouseSeed;

        uint hash = spouse.Name.Aggregate(HashOffset, (current, character) => unchecked((current ^ character) * HashPrime));
        return (int)(hash % SpouseSeedModulo);
    }

    public static double AcceptChance(Farmer farmer, NPC spouse, ChoreId id, SpouseProfile profile, ModConfig config)
    {
        int hearts = farmer.getFriendshipHeartLevelForNPC(spouse.Name);
        double chance = BaseChance + (hearts - config.MinHearts) * ChancePerHeartAboveMinimum;

        if (farmer.friendshipData.TryGetValue(spouse.Name, out Friendship friendship) && friendship.GiftsToday > 0)
            chance += GiftTodayBonus;

        if (config.SpousePreferences)
            chance *= Math.Min(profile.WeightFor(id), MaxPreferenceFactor);

        return Math.Clamp(chance, MinChance, MaxChance);
    }
}
