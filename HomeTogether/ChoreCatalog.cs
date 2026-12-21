using HomeTogether.Chores;

namespace HomeTogether;

public static class ChoreCatalog
{
    public static IReadOnlyList<IChore> All { get; } = new IChore[]
    {
        new WaterCropsChore(),
        new FeedAnimalsChore(),
        new PetAnimalsChore(),
        new FillPetBowlChore(),
        new WaterSlimesChore(),
        new RepairFencesChore(),
        new MakeBreakfastChore(),
        new BirthdayGiftChore(),
        new CollectAnimalProductsChore(),
        new ClearDebrisChore(),
        new RefillCrabPotsChore()
    };
}
