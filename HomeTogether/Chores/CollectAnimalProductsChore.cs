using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.GameData.FarmAnimals;
using StardewValley.Objects;
using SObject = StardewValley.Object;

namespace HomeTogether.Chores;

public sealed class CollectAnimalProductsChore : IChore
{
    private const string AutoGrabberQualifiedId = "(BC)165";
    private const string CountToken = "count";
    private const int NormalYield = 1;
    private const int AnimalCrackerYield = 2;

    public ChoreId Id => ChoreId.CollectAnimalProducts;

    public ChoreResult TryPerform(ChoreContext context)
    {
        List<AnimalHouse> houses = context.Farm.buildings
            .Select(building => building.GetIndoors())
            .OfType<AnimalHouse>()
            .Where(house => house.animals.Values.Any())
            .ToList();

        if (houses.Count == 0)
            return ChoreResult.Skipped("no animal houses with animals");

        int collected = 0;
        int withoutChest = 0;
        foreach (AnimalHouse house in houses.Where(house => !HasAutoGrabber(house)))
        {
            Chest? chest = StorageChests.In(house).FirstOrDefault();
            if (chest is null)
            {
                withoutChest++;
                continue;
            }

            collected += CollectFloorProducts(house, chest) + HarvestAnimals(house, chest);
        }

        if (collected == 0)
            return ChoreResult.Skipped(withoutChest > 0 ? $"nothing collected; {withoutChest} buildings have no chest" : "nothing to collect");

        return ChoreResult.Done(
            $"stored {collected} animal products",
            new Dictionary<string, string> { [CountToken] = collected.ToString() });
    }

    private static bool HasAutoGrabber(AnimalHouse house) =>
        house.objects.Values.Any(item => item.QualifiedItemId == AutoGrabberQualifiedId);

    private static int CollectFloorProducts(AnimalHouse house, Chest chest)
    {
        List<KeyValuePair<Vector2, SObject>> products = house.objects.Pairs
            .Where(pair => pair.Value.IsSpawnedObject)
            .ToList();

        int stored = 0;
        foreach ((Vector2 tile, SObject product) in products)
        {
            int amount = product.Stack;
            product.IsSpawnedObject = false;
            if (!StorageChests.TryStore(chest, product))
            {
                product.IsSpawnedObject = true;
                continue;
            }

            house.objects.Remove(tile);
            stored += amount;
        }

        return stored;
    }

    private static int HarvestAnimals(AnimalHouse house, Chest chest)
    {
        int stored = 0;
        foreach (FarmAnimal animal in house.animals.Values.Where(IsReadyForTool))
        {
            int amount = animal.hasEatenAnimalCracker.Value ? AnimalCrackerYield : NormalYield;
            Item product = ItemRegistry.Create(animal.currentProduce.Value, amount, animal.produceQuality.Value);
            if (!StorageChests.TryStore(chest, product))
                continue;

            animal.HandleStatsOnProduceCollected(product, (uint)amount);
            animal.currentProduce.Value = null;
            animal.ReloadTextureIfNeeded();
            stored += amount;
        }

        return stored;
    }

    private static bool IsReadyForTool(FarmAnimal animal) =>
        !string.IsNullOrEmpty(animal.currentProduce.Value) && animal.GetHarvestType() == FarmAnimalHarvestType.HarvestWithTool;
}
