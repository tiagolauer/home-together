using StardewValley;
using StardewValley.Objects;

namespace HomeTogether.Chores;

public static class StorageChests
{
    public static IEnumerable<Chest> In(GameLocation location) =>
        location.objects.Values.OfType<Chest>().Where(IsStorage);

    public static bool TryStore(Chest chest, Item item) =>
        Utility.canItemBeAddedToThisInventoryList(item, chest.GetItemsForPlayer(), chest.GetActualCapacity())
        && chest.addItem(item) is null;

    private static bool IsStorage(Chest chest) =>
        chest.playerChest.Value
        && chest.SpecialChestType is Chest.SpecialChestTypes.None or Chest.SpecialChestTypes.BigChest or Chest.SpecialChestTypes.JunimoChest;
}
