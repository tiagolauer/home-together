using StardewValley;

namespace HomeTogether;

public sealed record ChoreContext(Farmer Farmer, NPC Spouse, Farm Farm, Random Random, ModConfig Config);
