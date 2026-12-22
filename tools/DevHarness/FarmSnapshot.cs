using StardewValley;
using StardewValley.Buildings;
using StardewValley.Locations;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using SObject = StardewValley.Object;

namespace HomeTogether.DevHarness;

public sealed record FarmSnapshot(
    int DryCrops,
    int HayInTroughs,
    int HayInSilos,
    int Animals,
    int UnpettedAnimals,
    int DryPetBowls,
    int DrySlimeSpots,
    int DamagedFences,
    int FridgeItems,
    int BirthdayNpcPoints,
    int UncollectedProducts,
    int ProductsInAnimalChests,
    int FarmDebris,
    int UnbaitedCrabPots,
    int BaitInChests,
    string SpouseLocation,
    string SpouseTopDialogue)
{
    private const string GreenhouseName = "Greenhouse";
    private const string HayQualifiedId = "(O)178";
    private const string None = "none";

    public static FarmSnapshot Take(string birthdayNpc)
    {
        Farm farm = Game1.getFarm();
        Farmer player = Game1.player;
        FarmHouse home = Utility.getHomeOfFarmer(player);
        List<GameLocation> indoors = farm.buildings.Select(building => building.GetIndoors()).OfType<GameLocation>().ToList();
        List<FarmAnimal> animals = farm.animals.Values.Concat(indoors.SelectMany(location => location.animals.Values)).ToList();
        NPC? spouse = HarnessSpouses.Of(player).FirstOrDefault();

        return new FarmSnapshot(
            DryCrops: CropLocations(farm, home).Sum(CountDryCrops),
            HayInTroughs: indoors.OfType<AnimalHouse>().Sum(house => house.objects.Values.Count(item => item.QualifiedItemId == HayQualifiedId)),
            HayInSilos: farm.piecesOfHay.Value,
            Animals: animals.Count,
            UnpettedAnimals: animals.Count(animal => !animal.wasPet.Value && !animal.wasAutoPet.Value),
            DryPetBowls: farm.buildings.OfType<PetBowl>().Count(bowl => !bowl.watered.Value),
            DrySlimeSpots: indoors.OfType<SlimeHutch>().Sum(hutch => hutch.waterSpots.Count(spot => !spot)),
            DamagedFences: farm.objects.Values.OfType<Fence>().Count(fence => fence.health.Value < fence.maxHealth.Value),
            FridgeItems: home.fridge.Value?.Items.OfType<Item>().Sum(item => item.Stack) ?? 0,
            BirthdayNpcPoints: player.friendshipData.TryGetValue(birthdayNpc, out Friendship friendship) ? friendship.Points : -1,
            UncollectedProducts: indoors.OfType<AnimalHouse>().Sum(house => house.objects.Values.Count(item => item.IsSpawnedObject) + house.animals.Values.Count(animal => !string.IsNullOrEmpty(animal.currentProduce.Value) && animal.GetHarvestType() == StardewValley.GameData.FarmAnimals.FarmAnimalHarvestType.HarvestWithTool)),
            ProductsInAnimalChests: indoors.OfType<AnimalHouse>().SelectMany(house => house.objects.Values.OfType<Chest>()).Sum(chest => chest.Items.OfType<Item>().Sum(item => item.Stack)),
            FarmDebris: farm.objects.Values.Count(item => item.IsWeeds() || item.IsTwig() || item.QualifiedItemId == "(O)343" || item.QualifiedItemId == "(O)450"),
            UnbaitedCrabPots: farm.objects.Values.OfType<CrabPot>().Count(pot => pot.bait.Value is null && pot.heldObject.Value is null),
            BaitInChests: farm.objects.Values.OfType<Chest>().Sum(chest => chest.Items.OfType<Item>().Where(item => item.Category == SObject.baitCategory).Sum(item => item.Stack)),
            SpouseLocation: spouse?.currentLocation?.Name ?? None,
            SpouseTopDialogue: FirstLineOf(spouse));
    }

    private static string FirstLineOf(NPC? spouse)
    {
        if (spouse is null)
            return None;

        if (spouse.CurrentDialogue.Count > 0)
            return spouse.CurrentDialogue.Peek().getCurrentDialogue();

        return spouse.currentMarriageDialogue.Count > 0 ? spouse.currentMarriageDialogue[0].GetDialogue(spouse).getCurrentDialogue() : None;
    }

    private static IEnumerable<GameLocation> CropLocations(Farm farm, FarmHouse home)
    {
        yield return farm;

        GameLocation? greenhouse = Game1.getLocationFromName(GreenhouseName);
        if (greenhouse is not null)
            yield return greenhouse;

        yield return home;
    }

    private static int CountDryCrops(GameLocation location)
    {
        IEnumerable<HoeDirt> ground = location.terrainFeatures.Values.OfType<HoeDirt>();
        IEnumerable<HoeDirt> pots = location.objects.Values.OfType<IndoorPot>().Select(pot => pot.hoeDirt.Value).OfType<HoeDirt>();
        return ground.Concat(pots).Count(dirt => dirt.crop is not null && dirt.state.Value == HoeDirt.dry);
    }
}
