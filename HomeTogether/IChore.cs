using StardewValley;

namespace HomeTogether;

public interface IChore
{
    ChoreId Id { get; }

    ChoreResult TryPerform(ChoreContext context);

    bool CanBeDoneBy(NPC spouse) => true;

    bool CanBeAskedForTomorrow(Farmer farmer, NPC spouse) => true;
}
