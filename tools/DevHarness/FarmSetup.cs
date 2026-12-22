using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Locations;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using SObject = StardewValley.Object;

namespace HomeTogether.DevHarness;

public sealed class FarmSetup
{
    private const int MarriedFriendshipPoints = 3500;
    private const int KitchenUpgradeLevel = 1;
    private const int SiloHay = 200;
    private const string ParsnipSeedsId = "472";
    private const string WoodFenceId = "322";
    private const string GreenhouseName = "Greenhouse";
    private const string SunnyWeather = "Sun";
    private const string HayQualifiedId = "(O)178";
    private const int CropRowLength = 6;
    private const int FenceCount = 6;
    private const string EggQualifiedId = "(O)176";
    private const string MilkItemId = "184";
    private const string BaitQualifiedId = "(O)685";
    private const int BaitStack = 5;
    private const int CrabPotCount = 3;
    private static readonly string[] DebrisQualifiedIds = { "(O)343", "(O)450", "(O)294", "(O)675" };
    private const int DebrisCount = 15;
    private const string BirthdayGiftDayKey = "Alaska.HomeTogether/BirthdayGiftDay";

    private static readonly Vector2 CoopTile = new(30, 20);
    private static readonly Vector2 BarnTile = new(38, 20);
    private static readonly Vector2 SlimeHutchTile = new(47, 20);
    private static readonly Vector2 SiloTile = new(60, 20);
    private static readonly Vector2 PetBowlTile = new(64, 20);
    private static readonly Vector2 CropRowStart = new(30, 30);
    private static readonly Vector2 FenceRowStart = new(30, 33);
    private static readonly Vector2 GreenhouseCropTile = new(10, 15);
    private static readonly Vector2 HousePotTile = new(8, 8);
    private static readonly Vector2 DebrisRowStart = new(30, 36);
    private static readonly Vector2 CrabPotRowStart = new(30, 39);
    private static readonly Vector2 BaitChestTile = new(36, 39);

    private readonly IMonitor monitor;

    public FarmSetup(IMonitor monitor)
    {
        this.monitor = monitor;
    }

    public void Run(string spouseName, string birthdayNpc, int dayBeforeBirthday)
    {
        Farmer player = Game1.player;
        Farm farm = Game1.getFarm();

        Marry(player, spouseName);
        Meet(player, birthdayNpc);
        if (player.HouseUpgradeLevel < KitchenUpgradeLevel)
            player.daysUntilHouseUpgrade.Value = 1;
        Game1.dayOfMonth = dayBeforeBirthday;
        player.modData.Remove(BirthdayGiftDayKey);
        Game1.weatherForTomorrow = SunnyWeather;

        if (!farm.buildings.Any(building => building.buildingType.Value == "Coop"))
            BuildBuildingsAndAnimals(farm, player);

        farm.piecesOfHay.Value = SiloHay;

        for (int offset = 0; offset < CropRowLength; offset++)
            PlantDry(farm, player, CropRowStart + new Vector2(offset, 0));

        GameLocation? greenhouse = Game1.getLocationFromName(GreenhouseName);
        if (greenhouse is not null)
            PlantDry(greenhouse, player, GreenhouseCropTile);

        PlacePot(Utility.getHomeOfFarmer(player), player, HousePotTile);

        for (int offset = 0; offset < FenceCount; offset++)
            PlaceDamagedFence(farm, FenceRowStart + new Vector2(offset, 0));

        PlaceExtraChoreState(farm);

        monitor.Log($"Setup done: married to {spouseName}, met {birthdayNpc}, day set to {dayBeforeBirthday}, buildings, 3 animals, {SiloHay} hay, {CropRowLength + 2} dry crops, {FenceCount} damaged fences, chests in the animal houses, {DebrisCount} debris and {CrabPotCount} unbaited crab pots. Run htdev_newday next.", LogLevel.Info);
    }

    private void BuildBuildingsAndAnimals(Farm farm, Farmer player)
    {
        AnimalHouse coop = BuildAnimalHouse(farm, player, "Coop", CoopTile);
        AnimalHouse barn = BuildAnimalHouse(farm, player, "Barn", BarnTile);
        Build(farm, player, "Slime Hutch", SlimeHutchTile);
        Build(farm, player, "Silo", SiloTile);
        if (!farm.buildings.OfType<PetBowl>().Any())
            Build(farm, player, "Pet Bowl", PetBowlTile);

        Adopt(coop, player, "White Chicken");
        Adopt(coop, player, "Brown Chicken");
        Adopt(barn, player, "White Cow");
    }

    public void Dirty(string birthdayNpc)
    {
        Farm farm = Game1.getFarm();
        Farmer player = Game1.player;
        FarmHouse home = Utility.getHomeOfFarmer(player);
        List<GameLocation> indoors = farm.buildings.Select(building => building.GetIndoors()).OfType<GameLocation>().ToList();

        foreach (GameLocation location in new GameLocation?[] { farm, Game1.getLocationFromName(GreenhouseName), home }.OfType<GameLocation>())
        {
            IEnumerable<HoeDirt> ground = location.terrainFeatures.Values.OfType<HoeDirt>();
            IEnumerable<HoeDirt> pots = location.objects.Values.OfType<IndoorPot>().Select(pot => pot.hoeDirt.Value).OfType<HoeDirt>();
            foreach (HoeDirt dirt in ground.Concat(pots).Where(dirt => dirt.crop is not null))
                dirt.state.Value = HoeDirt.dry;
        }

        foreach (FarmAnimal animal in farm.animals.Values.Concat(indoors.SelectMany(location => location.animals.Values)))
        {
            animal.wasPet.Value = false;
            animal.wasAutoPet.Value = false;
        }

        foreach (AnimalHouse house in indoors.OfType<AnimalHouse>())
        {
            List<Microsoft.Xna.Framework.Vector2> hayTiles = house.objects.Pairs.Where(pair => pair.Value.QualifiedItemId == HayQualifiedId).Select(pair => pair.Key).ToList();
            foreach (Microsoft.Xna.Framework.Vector2 tile in hayTiles)
                house.objects.Remove(tile);
        }

        DryWaterSpots();

        foreach (Fence fence in farm.objects.Values.OfType<Fence>())
            fence.health.Value = fence.maxHealth.Value / 2;

        player.modData.Remove(BirthdayGiftDayKey);

        PlaceExtraChoreState(farm);

        monitor.Log("Farm state reset for a forced chore run.", LogLevel.Info);
    }

    public static void DryWaterSpots()
    {
        Farm farm = Game1.getFarm();
        foreach (PetBowl bowl in farm.buildings.OfType<PetBowl>())
            bowl.watered.Value = false;

        foreach (SlimeHutch hutch in farm.buildings.Select(building => building.GetIndoors()).OfType<SlimeHutch>())
        {
            for (int spot = 0; spot < hutch.waterSpots.Count; spot++)
                hutch.waterSpots[spot] = false;
        }
    }

    private static void PlaceExtraChoreState(Farm farm)
    {
        foreach (Building building in farm.buildings.Where(building => building.GetIndoors() is AnimalHouse))
        {
            AnimalHouse house = (AnimalHouse)building.GetIndoors();
            if (!house.objects.Values.OfType<Chest>().Any())
                PlaceAtFreeTile(house, new Chest(true));

            if (building.buildingType.Value == "Coop" && !house.objects.Values.Any(item => item.IsSpawnedObject))
                PlaceAtFreeTile(house, SpawnedEgg());

            foreach (FarmAnimal animal in house.animals.Values.Where(animal => animal.GetHarvestType() == StardewValley.GameData.FarmAnimals.FarmAnimalHarvestType.HarvestWithTool))
                animal.currentProduce.Value = MilkItemId;
        }

        for (int offset = 0; offset < DebrisCount; offset++)
        {
            Vector2 tile = DebrisRowStart + new Vector2(offset % 8, offset / 8);
            farm.terrainFeatures.Remove(tile);
            farm.objects[tile] = ItemRegistry.Create<SObject>(DebrisQualifiedIds[offset % DebrisQualifiedIds.Length]);
        }

        for (int offset = 0; offset < CrabPotCount; offset++)
        {
            Vector2 tile = CrabPotRowStart + new Vector2(offset, 0);
            farm.terrainFeatures.Remove(tile);
            farm.objects[tile] = new CrabPot { TileLocation = tile };
        }

        farm.terrainFeatures.Remove(BaitChestTile);
        Chest baitChest = new(true) { TileLocation = BaitChestTile };
        baitChest.addItem(ItemRegistry.Create(BaitQualifiedId, BaitStack));
        farm.objects[BaitChestTile] = baitChest;
    }

    private static SObject SpawnedEgg()
    {
        SObject egg = ItemRegistry.Create<SObject>(EggQualifiedId);
        egg.IsSpawnedObject = true;
        return egg;
    }

    private static void PlaceAtFreeTile(GameLocation location, SObject item)
    {
        int width = location.Map.Layers[0].LayerWidth;
        int height = location.Map.Layers[0].LayerHeight;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector2 tile = new(x, y);
                if (!location.CanItemBePlacedHere(tile))
                    continue;

                item.TileLocation = tile;
                location.objects[tile] = item;
                return;
            }
        }

        throw new InvalidOperationException($"No free tile in {location.NameOrUniqueName}.");
    }

    private static void Marry(Farmer player, string spouseName)
    {
        AddSpouse(player, spouseName);
        player.spouse = spouseName;
    }

    public static void AddSpouse(Farmer player, string spouseName)
    {
        Friendship friendship = FriendshipWith(player, spouseName);
        friendship.Points = MarriedFriendshipPoints;
        friendship.Status = FriendshipStatus.Married;
        friendship.WeddingDate = WorldDate.Now();
    }

    private static void Meet(Farmer player, string npcName)
    {
        FriendshipWith(player, npcName);
    }

    private static Friendship FriendshipWith(Farmer player, string npcName)
    {
        if (player.friendshipData.TryGetValue(npcName, out Friendship existing))
            return existing;

        Friendship created = new();
        player.friendshipData[npcName] = created;
        return created;
    }

    private AnimalHouse BuildAnimalHouse(Farm farm, Farmer player, string type, Vector2 tile)
    {
        Building building = Build(farm, player, type, tile);
        return building.GetIndoors() as AnimalHouse
            ?? throw new InvalidOperationException($"{type} has no animal house interior.");
    }

    private Building Build(Farm farm, Farmer player, string type, Vector2 tile)
    {
        ClearArea(farm, new Rectangle((int)tile.X - 1, (int)tile.Y - 1, 14, 9));
        if (!farm.buildStructure(type, tile, player, out Building? building, magicalConstruction: true, skipSafetyChecks: true) || building is null)
            throw new InvalidOperationException($"Could not build {type} at {tile}.");

        building.daysOfConstructionLeft.Value = 0;
        monitor.Log($"Built {type} at {tile}.", LogLevel.Trace);
        return building;
    }

    private static void Adopt(AnimalHouse house, Farmer player, string type)
    {
        FarmAnimal animal = new(type, Game1.Multiplayer.getNewID(), player.UniqueMultiplayerID);
        house.adoptAnimal(animal);
    }

    private static void PlantDry(GameLocation location, Farmer player, Vector2 tile)
    {
        location.objects.Remove(tile);
        HoeDirt dirt = new(HoeDirt.dry, location);
        location.terrainFeatures[tile] = dirt;
        dirt.plant(ParsnipSeedsId, player, false);
    }

    private static void PlacePot(GameLocation location, Farmer player, Vector2 tile)
    {
        location.objects.Remove(tile);
        IndoorPot pot = new(tile);
        location.objects[tile] = pot;
        pot.hoeDirt.Value.plant(ParsnipSeedsId, player, false);
    }

    private static void PlaceDamagedFence(Farm farm, Vector2 tile)
    {
        farm.objects.Remove(tile);
        farm.terrainFeatures.Remove(tile);
        Fence fence = new(tile, WoodFenceId, false);
        farm.objects[tile] = fence;
        fence.health.Value = fence.maxHealth.Value / 2;
    }

    private static void ClearArea(Farm farm, Rectangle area)
    {
        for (int x = area.Left; x < area.Right; x++)
        {
            for (int y = area.Top; y < area.Bottom; y++)
            {
                Vector2 tile = new(x, y);
                farm.objects.Remove(tile);
                farm.terrainFeatures.Remove(tile);
            }
        }

        farm.resourceClumps.RemoveWhere(clump => area.Intersects(clump.getBoundingBox()));
    }
}
