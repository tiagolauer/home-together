# Home Together Dev Harness

Test-only SMAPI mod. Never ship it.

It prepares a save for testing (marriage at 14 hearts, coop, barn, slime hutch, silo, animals, hay, dry crops, damaged fences, a garden pot, a greenhouse crop, a chest, an egg and milk in the animal houses, weeds and stones, unbaited crab pots with a bait chest, and Lewis's birthday the next morning) and compares the farm before and after the chores run.

## Use

1. `dotnet build -c Release` here. It never copies itself into the game's `Mods` folder on its own; copy `bin/Release/net6.0` into a mods folder used only for testing, or build with `-p:EnableModDeploy=true -p:GameModsPath=<test mods folder>`.
2. Start a **new** save with SMAPI. Do not use a save you care about: the setup changes it.
3. Send commands either in the SMAPI console or by writing one per line to `Mods/HomeTogether.DevHarness/commands.txt` (read every second, then deleted).

| Command | What it does |
|---|---|
| `htdev_setup [spouse]` | Prepares the farm and sets the date to the day before Lewis's birthday |
| `htdev_newday` | Sends the player to bed and sleeps; the pet bowl and slime water the game fills overnight are emptied again, then the DayStarted run is compared automatically |
| `htdev_check [chore]` | Resets the farm state, runs `hometogether_run` and compares |
| `htdev_dirty` | Resets the farm state only |
| `htdev_marry <npc>` | Marries one more NPC, for multi-spouse tests; the main spouse stays the same |
| `htdev_spouses` | Prints every spouse's place, marriage queue and top line (also printed after each day start) |
| `htdev_away [spouse]` / `htdev_home [spouse]` | Moves a spouse (the main one by default) to town or back home |
| `htdev_say [spouse]` | Talks to a spouse through the game's own conversation, so the queued line shows as it would for a player |
| `htdev_talk [spouse]` | Walks to a spouse and talks |
| `htdev_daystart` | Host only: runs Home Together's day start again for every online farmer, so a farmhand gets a real chore report without a new day |
| `htdev_request <chore> [spouse]` | Stores a request for that chore tomorrow, as if that spouse had accepted; without a spouse it is stored the 2.1 way, which belongs to the main spouse |
| `htdev_report` | Prints the current state |

For a real-day test, set every `DailyChance` to `1`, turn on the chores that are off by default (`CollectAnimalProducts`, `ClearDebris`, `RefillCrabPots`) and set `MaxChoresPerDay` to `11` in Home Together's config first.

To turn the harness off, rename its folder in `Mods` to start with a dot.
