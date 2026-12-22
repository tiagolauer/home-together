using HomeTogether.Spouses;
using StardewValley;

namespace HomeTogether;

public sealed record ChoreDay(Farmer Farmer, IReadOnlyList<NPC> Helpers, IReadOnlyList<string> LeftOut, Farm Farm, Random Random, ModConfig Config)
{
    public ChoreContext For(NPC helper) => new(Farmer, helper, Farm, Random, Config);
}

public sealed record ChoreHelper(NPC Spouse, SpouseProfile Profile);
