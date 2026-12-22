using StardewValley;

namespace HomeTogether.DevHarness;

public static class HarnessSpouses
{
    private const string None = "none";

    public static IReadOnlyList<NPC> Of(Farmer farmer)
    {
        List<NPC> married = farmer.friendshipData.Pairs
            .Where(pair => pair.Value.IsMarried() || pair.Value.IsRoommate())
            .Select(pair => Game1.getCharacterFromName(pair.Key))
            .Where(npc => npc is not null)
            .OrderBy(npc => npc.Name == farmer.spouse ? 0 : 1)
            .ThenBy(npc => npc.Name, StringComparer.Ordinal)
            .ToList();

        return married;
    }

    public static NPC? Pick(Farmer farmer, string[] args, int index)
    {
        IReadOnlyList<NPC> spouses = Of(farmer);
        return args.Length > index
            ? spouses.FirstOrDefault(npc => npc.Name.Equals(args[index], StringComparison.OrdinalIgnoreCase))
            : spouses.FirstOrDefault();
    }

    public static string Describe(NPC spouse)
    {
        string queue = string.Join(", ", spouse.currentMarriageDialogue.Select(reference => $"{reference.DialogueFile}:{reference.DialogueKey}"));
        string top = spouse.CurrentDialogue.Count > 0 ? spouse.CurrentDialogue.Peek().getCurrentDialogue() : None;
        return $"{spouse.Name} at {spouse.currentLocation?.Name ?? None} {spouse.TilePoint}: marriage queue [{queue}], top of stack: {top}";
    }
}
