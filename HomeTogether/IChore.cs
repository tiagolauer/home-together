namespace HomeTogether;

public interface IChore
{
    ChoreId Id { get; }

    ChoreResult TryPerform(ChoreContext context);
}
