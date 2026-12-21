using StardewValley;

namespace HomeTogether.Chores;

public sealed class PetAnimalsChore : IChore
{
    private const bool IsAutoPet = true;

    public ChoreId Id => ChoreId.PetAnimals;

    public ChoreResult TryPerform(ChoreContext context)
    {
        List<FarmAnimal> unpetted = AnimalLocations(context.Farm)
            .SelectMany(location => location.animals.Values)
            .Where(animal => !animal.wasPet.Value && !animal.wasAutoPet.Value)
            .ToList();

        if (unpetted.Count == 0)
            return ChoreResult.Skipped("no animals left to pet");

        foreach (FarmAnimal animal in unpetted)
            animal.pet(context.Farmer, IsAutoPet);

        return ChoreResult.Done($"petted {unpetted.Count} animals");
    }

    private static IEnumerable<GameLocation> AnimalLocations(Farm farm)
    {
        yield return farm;

        foreach (AnimalHouse house in farm.buildings.Select(building => building.GetIndoors()).OfType<AnimalHouse>())
            yield return house;
    }
}
