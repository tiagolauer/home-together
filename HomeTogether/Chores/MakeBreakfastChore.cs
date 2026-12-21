using StardewValley;
using StardewValley.Locations;
using StardewValley.Objects;

namespace HomeTogether.Chores;

public sealed class MakeBreakfastChore : IChore
{
    private const int KitchenUpgradeLevel = 1;
    private const string DishToken = "dish";

    private static readonly string[] BreakfastItemIds =
    {
        "(O)194",
        "(O)195",
        "(O)210",
        "(O)211",
        "(O)201"
    };

    public ChoreId Id => ChoreId.MakeBreakfast;

    public ChoreResult TryPerform(ChoreContext context)
    {
        FarmHouse home = Utility.getHomeOfFarmer(context.Farmer);
        if (home.upgradeLevel < KitchenUpgradeLevel)
            return ChoreResult.Skipped("the farmhouse has no kitchen yet");

        Chest? fridge = home.fridge.Value;
        if (fridge is null)
            return ChoreResult.Skipped("the farmhouse has no fridge");

        string itemId = BreakfastItemIds[context.Random.Next(BreakfastItemIds.Length)];
        Item dish = ItemRegistry.Create(itemId);
        string dishName = dish.DisplayName.ToLowerInvariant();

        Item? leftover = fridge.addItem(dish);
        if (leftover is not null)
            return ChoreResult.Failed("the fridge is full");

        return ChoreResult.Done(
            $"left {itemId} in the fridge",
            new Dictionary<string, string> { [DishToken] = dishName });
    }
}
