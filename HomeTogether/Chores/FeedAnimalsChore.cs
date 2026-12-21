using StardewValley;

namespace HomeTogether.Chores;

public sealed class FeedAnimalsChore : IChore
{
    private const string HayItemId = "(O)178";

    public ChoreId Id => ChoreId.FeedAnimals;

    public ChoreResult TryPerform(ChoreContext context)
    {
        if (context.Farm.piecesOfHay.Value <= 0)
            return ChoreResult.Skipped("no hay in the silos");

        List<AnimalHouse> houses = context.Farm.buildings
            .Select(building => building.GetIndoors())
            .OfType<AnimalHouse>()
            .Where(house => house.animals.Values.Any())
            .ToList();

        if (houses.Count == 0)
            return ChoreResult.Skipped("no animal houses with animals");

        int filled = houses.Sum(FillTroughs);

        return filled == 0
            ? ChoreResult.Skipped("every trough was already full")
            : ChoreResult.Done($"filled {filled} troughs in {houses.Count} buildings");
    }

    private static int FillTroughs(AnimalHouse house)
    {
        int before = CountHay(house);
        house.feedAllAnimals();
        return CountHay(house) - before;
    }

    private static int CountHay(AnimalHouse house) =>
        house.objects.Values.Count(item => item.QualifiedItemId == HayItemId);
}
