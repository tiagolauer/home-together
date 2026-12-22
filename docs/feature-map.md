# Feature map — Home Together

Update this file in the same commit whenever a chore, setting, message, command or event changes.

## How to run

1. `cd HomeTogether && dotnet build -c Release` (deploys to the game's `Mods/HomeTogether`).
2. Launch `StardewModdingAPI.exe` from the game folder.
3. Load a save where the player is married (or has a roommate) with at least `MinHearts` hearts and the spouse at home.

## Daily flow

| Feature | How to reach it | Code |
|---|---|---|
| Daily chore run | Start a new day; the host runs it for every online player married to an NPC, with enough hearts and the spouse at home | `HomeTogether/ModEntry.cs` (`OnDayStarted`, `RunDayFor`) |
| Farmhand report | The host sends each farmhand the chores done and who did each; the farmhand builds the lines and corner messages locally (an unknown or missing name goes to its main spouse) | `ModEntry.SendReport`, `ModEntry.OnModMessageReceived`, `HomeTogether/ChoreReportMessage.cs` |
| Spouses of a player | Every NPC married to the player (roommates too, fiancés not); the main spouse first, then the rest by name | `HomeTogether/Spouses/SpouseRoster.cs` |
| Helpers of the day (hearts, at home; `AllSpousesHelp`) | Automatic before any run; each spouse is judged alone and the trace log lists who helps and who was left out | `HomeTogether/ChoreContextFactory.cs`, `HomeTogether/ChoreDay.cs` |
| Chore order, chances, who does each chore and daily limit | Automatic on each run; with several helpers each chore goes to one of them, weighted by their preferences; the limit is per household | `HomeTogether/ChoreRunner.cs` (`RunDay`, `PickHelper`), `IChore.CanBeDoneBy` |
| Spouse line about the chores | One line per spouse who did something, on the first talk with that spouse that day, ahead of the game's own marriage lines | `HomeTogether/ModEntry.cs` (`Report`), `HomeTogether/ChoreMessages.cs` (`DialogueFor`), `HomeTogether/Spouses/SpouseDialogue.cs` (queued as the first marriage line, asset `Mods/Alaska.HomeTogether/Dialogue`, one unsaid line kept per spouse; queued again until it is said if the game drops it, for example at 18:00, and forgotten at the end of the day) |
| Spouse personality (chore weights, own lines) | Automatic; asset `Mods/Alaska.HomeTogether/Spouses`, defaults in `assets/spouses.json` | `HomeTogether/Spouses/` (`SpouseProfileAsset`, `SpouseProfileResolver`, `SpouseProfile`), `ChoreRunner.ChanceFor`, `ChoreMessages.DialogueFor` |
| Ask for help tomorrow | Close a conversation with any spouse who can help (once per day per spouse; an accepted request or "Not now" ends the questions for the day; `AllowRequests`); console `hometogether_ask [<spouse>]` | `HomeTogether/Requests/` (`ChoreRequestMenu`, `RequestJudge`, `ChoreRequestStore`, which stores the asked spouse), `ModEntry.OnMenuChanged`, `ModEntry.AssignRequest` and `CarryOverRequest` (kept for the next day when the asked spouse is away or below the hearts, dropped when they can no longer help), `ChoreRunner.RunDay` |
| Corner messages | `ShowHudMessages: true`; one per second once the player can move | `HomeTogether/ModEntry.cs` (`OnOneSecondUpdateTicked`), `ChoreMessages.HudFor` |
| Text in every game language (en, pt, es, de, fr, it, ru, zh, ja, ko, tr, hu), including the default spouse lines | Game language | `HomeTogether/i18n/*.json`; chore lists are joined with `dialogue.separator` and `dialogue.and` as written, spaces included (`ChoreMessages.JoinNaturally`) |
| Settings file | `Mods/HomeTogether/config.json` | `HomeTogether/ModConfig.cs`, `HomeTogether/ChoreSettings.cs` |
| Settings menu | Title screen cog or in-game options, with Generic Mod Config Menu installed | `HomeTogether/Integrations/ConfigMenu.cs`, `IGenericModConfigMenuApi.cs` |
| Run now | SMAPI console: `hometogether_run [all|<chore>]` | `HomeTogether/ModEntry.cs` (`OnRunCommand`), `ChoreRunner.RunForced` |

## Chores

| Chore | In-game effect | Code |
|---|---|---|
| WaterCrops | Dry crops watered on the farm, greenhouse and farmhouse pots | `HomeTogether/Chores/WaterCropsChore.cs` |
| FeedAnimals | Empty hay troughs filled from the silos; skipped when all are full | `HomeTogether/Chores/FeedAnimalsChore.cs` |
| PetAnimals | Unpetted animals auto-petted (`wasAutoPet`) | `HomeTogether/Chores/PetAnimalsChore.cs` |
| FillPetBowl | Pet bowl full | `HomeTogether/Chores/FillPetBowlChore.cs` |
| WaterSlimes | Slime hutch water spots full | `HomeTogether/Chores/WaterSlimesChore.cs` |
| RepairFences | Fences below half their health back to full health | `HomeTogether/Chores/RepairFencesChore.cs` |
| MakeBreakfast | Breakfast dish in the fridge | `HomeTogether/Chores/MakeBreakfastChore.cs` |
| BirthdayGift | Birthday villager gains friendship, once per day (`modData`) | `HomeTogether/Chores/BirthdayGiftChore.cs` |
| CollectAnimalProducts (off by default) | Floor products and milk/wool from animal houses into a chest in the same building; skipped with an Auto-Grabber | `HomeTogether/Chores/CollectAnimalProductsChore.cs` |
| ClearDebris (off by default) | Up to `DebrisPerDay` weeds, stones and twigs removed from the farm, no drops | `HomeTogether/Chores/ClearDebrisChore.cs` |
| RefillCrabPots (off by default) | Bait from farm chests into empty crab pots in every location; skipped for pots whose owner is a Luremaster | `HomeTogether/Chores/RefillCrabPotsChore.cs` |

## How to verify

- Automated: `tools/DevHarness` (see its README). `htdev_setup` then `htdev_newday` prints PASS/FAIL for all 11 chores and the spouse line.
- Manual: the SMAPI log has one line per chore tried (`WaterCrops: Done (...)`; `Skipped` lines are TRACE level).
