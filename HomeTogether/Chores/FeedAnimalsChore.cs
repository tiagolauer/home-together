using StardewValley;

namespace HomeTogether.Chores;

public sealed class FeedAnimalsChore : IChore
{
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

        foreach (AnimalHouse house in houses)
            house.feedAllAnimals();

        return ChoreResult.Done($"fed animals in {houses.Count} buildings");
    }
}
