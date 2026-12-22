using StardewValley;

namespace HomeTogether.Spouses;

public static class SpouseRoster
{
    public static IReadOnlyList<NPC> SpousesOf(Farmer farmer)
    {
        List<NPC> married = farmer.friendshipData.Pairs
            .Where(pair => pair.Value.IsMarried() || pair.Value.IsRoommate())
            .Select(pair => pair.Key)
            .OrderBy(name => name, StringComparer.Ordinal)
            .Select(name => Game1.getCharacterFromName(name))
            .Where(npc => npc is not null)
            .ToList();

        NPC? main = married.FirstOrDefault(npc => npc.Name == farmer.spouse);
        if (main is null)
            return married;

        return married.Where(npc => npc != main).Prepend(main).ToList();
    }

    public static NPC? MainSpouseOf(Farmer farmer) => SpousesOf(farmer).FirstOrDefault();

    public static IReadOnlyList<NPC> CandidatesOf(Farmer farmer, ModConfig config)
    {
        IReadOnlyList<NPC> spouses = SpousesOf(farmer);
        return config.AllSpousesHelp ? spouses : spouses.Take(1).ToList();
    }

    public static NPC? CandidateNamed(Farmer farmer, ModConfig config, string name) =>
        CandidatesOf(farmer, config).FirstOrDefault(spouse => spouse.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    public static bool IsMainSpouse(Farmer farmer, NPC spouse) => MainSpouseOf(farmer)?.Name == spouse.Name;
}
