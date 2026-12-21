namespace HomeTogether.DevHarness;

public static class SnapshotComparison
{
    public static IEnumerable<string> Describe(FarmSnapshot before, FarmSnapshot after)
    {
        yield return Check("WaterCrops", before.DryCrops > 0 && after.DryCrops == 0, $"dry crops {before.DryCrops} -> {after.DryCrops}");
        yield return Check("FeedAnimals", after.HayInTroughs > before.HayInTroughs && after.HayInSilos < before.HayInSilos, $"hay in troughs {before.HayInTroughs} -> {after.HayInTroughs}, silos {before.HayInSilos} -> {after.HayInSilos}");
        yield return Check("PetAnimals", before.UnpettedAnimals > 0 && after.UnpettedAnimals == 0, $"unpetted {before.UnpettedAnimals} -> {after.UnpettedAnimals} of {after.Animals}");
        yield return Check("FillPetBowl", before.DryPetBowls > 0 && after.DryPetBowls == 0, $"dry bowls {before.DryPetBowls} -> {after.DryPetBowls}");
        yield return Check("WaterSlimes", before.DrySlimeSpots > 0 && after.DrySlimeSpots == 0, $"dry spots {before.DrySlimeSpots} -> {after.DrySlimeSpots}");
        yield return Check("RepairFences", before.DamagedFences > 0 && after.DamagedFences == 0, $"damaged {before.DamagedFences} -> {after.DamagedFences}");
        yield return Check("MakeBreakfast", after.FridgeItems == before.FridgeItems + 1, $"fridge {before.FridgeItems} -> {after.FridgeItems}");
        yield return Check("BirthdayGift", after.BirthdayNpcPoints > before.BirthdayNpcPoints, $"birthday npc points {before.BirthdayNpcPoints} -> {after.BirthdayNpcPoints}");
        yield return Check("CollectAnimalProducts", before.UncollectedProducts > 0 && after.UncollectedProducts == 0 && after.ProductsInAnimalChests - before.ProductsInAnimalChests == before.UncollectedProducts, $"uncollected {before.UncollectedProducts} -> {after.UncollectedProducts}, in chests {before.ProductsInAnimalChests} -> {after.ProductsInAnimalChests}");
        yield return Check("ClearDebris", before.FarmDebris > 0 && after.FarmDebris < before.FarmDebris, $"debris {before.FarmDebris} -> {after.FarmDebris}");
        yield return Check("RefillCrabPots", before.UnbaitedCrabPots > 0 && after.UnbaitedCrabPots < before.UnbaitedCrabPots && after.BaitInChests < before.BaitInChests, $"unbaited pots {before.UnbaitedCrabPots} -> {after.UnbaitedCrabPots}, bait in chests {before.BaitInChests} -> {after.BaitInChests}");
        yield return Check("SpouseDialogue", after.SpouseTopDialogue != before.SpouseTopDialogue, $"top dialogue: {after.SpouseTopDialogue}");
    }

    private static string Check(string name, bool passed, string detail) => $"{(passed ? "PASS" : "FAIL")} {name}: {detail}";
}
