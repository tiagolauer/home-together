using StardewValley.Buildings;

namespace HomeTogether.Chores;

public sealed class FillPetBowlChore : IChore
{
    public ChoreId Id => ChoreId.FillPetBowl;

    public ChoreResult TryPerform(ChoreContext context)
    {
        List<PetBowl> emptyBowls = context.Farm.buildings
            .OfType<PetBowl>()
            .Where(bowl => bowl.HasPet() && !bowl.watered.Value)
            .ToList();

        if (emptyBowls.Count == 0)
            return ChoreResult.Skipped("no pet has an empty bowl");

        foreach (PetBowl bowl in emptyBowls)
            bowl.watered.Value = true;

        return ChoreResult.Done($"filled {emptyBowls.Count} pet bowls");
    }
}
