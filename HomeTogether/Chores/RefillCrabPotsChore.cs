using StardewValley;
using StardewValley.Objects;
using SObject = StardewValley.Object;

namespace HomeTogether.Chores;

public sealed class RefillCrabPotsChore : IChore
{
    private const string CountToken = "count";
    private const string BaitQualifiedId = "(O)685";

    public ChoreId Id => ChoreId.RefillCrabPots;

    public ChoreResult TryPerform(ChoreContext context)
    {
        if (context.Farmer.professions.Contains(Farmer.mariner))
            return ChoreResult.Skipped("crab pots need no bait with the Mariner profession");

        List<CrabPot> empty = FindEmptyPots();
        if (empty.Count == 0)
            return ChoreResult.Skipped("no crab pots need bait");

        List<Chest> chests = FarmChests(context.Farm, context.Farmer).ToList();
        int baited = 0;
        foreach (CrabPot pot in empty)
        {
            SObject? bait = TakeBait(chests);
            if (bait is null)
                break;

            pot.bait.Value = bait;
            baited++;
        }

        if (baited == 0)
            return ChoreResult.Skipped($"{empty.Count} crab pots need bait, but the farm chests have no regular bait");

        return ChoreResult.Done(
            $"baited {baited} of {empty.Count} crab pots",
            new Dictionary<string, string> { [CountToken] = baited.ToString() });
    }

    private static List<CrabPot> FindEmptyPots()
    {
        List<CrabPot> pots = new();
        Utility.ForEachLocation(location =>
        {
            pots.AddRange(location.objects.Values.OfType<CrabPot>().Where(pot => pot.bait.Value is null && pot.heldObject.Value is null));
            return true;
        });

        return pots;
    }

    private static IEnumerable<Chest> FarmChests(Farm farm, Farmer farmer)
    {
        IEnumerable<GameLocation> locations = farm.buildings
            .Select(building => building.GetIndoors())
            .OfType<GameLocation>()
            .Prepend(Utility.getHomeOfFarmer(farmer))
            .Prepend(farm);

        return locations.SelectMany(location => location.objects.Values.OfType<Chest>().Where(chest => chest.playerChest.Value));
    }

    private static SObject? TakeBait(IEnumerable<Chest> chests)
    {
        foreach (Chest chest in chests)
        {
            Item? stack = chest.Items.FirstOrDefault(item => item?.QualifiedItemId == BaitQualifiedId);
            if (stack is null)
                continue;

            SObject? bait = stack.getOne() as SObject;
            if (bait is null)
                continue;

            if (stack.Stack > 1)
                stack.Stack--;
            else
                chest.Items.Remove(stack);

            return bait;
        }

        return null;
    }
}
