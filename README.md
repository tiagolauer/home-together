# Home Together

A SMAPI mod for Stardew Valley 1.6 where your spouse helps around the farm. Each morning they may do a few chores, and you decide which ones, how often and how many per day. The first time you talk to them that day, they tell you what they did.

Vanilla spouses already do one random chore now and then. Home Together runs alongside that and makes the routine configurable.

**Download:** [Nexus Mods](https://www.nexusmods.com/stardewvalley/mods/57450). SMAPI checks for updates there automatically.

## Chores

| Chore | What it does | Skipped when |
|---|---|---|
| WaterCrops | Waters dry crops on the farm, in the greenhouse and in garden pots inside the farmhouse | Nothing is dry; outdoor spots are skipped when it rains |
| FeedAnimals | Fills the hay troughs in coops and barns from the silos | The silos are empty, there are no animals, or every trough is already full |
| PetAnimals | Pets every animal not yet petted today, the same way an Auto-Petter does | Every animal was already petted |
| FillPetBowl | Fills the pet's water bowl | The bowl is already full |
| WaterSlimes | Fills the water spots in slime hutches | All spots are already full |
| RepairFences | Restores damaged fences to full health | No fence is damaged |
| MakeBreakfast | Leaves a breakfast dish in the fridge | The house has no kitchen yet, or the fridge is full |
| BirthdayGift | Brings a present to the villager whose birthday is today (once per day) | No birthday, it is the spouse's own, you have not met them, or a present was already brought today |

Your spouse only helps when they are home (in the farmhouse or on the farm) and you have at least `MinHearts` hearts with them.

## Configuration

Edit `config.json` (created on first launch), or use [Generic Mod Config Menu](https://www.nexusmods.com/stardewvalley/mods/5098) if you have it installed.

| Setting | Default | Meaning |
|---|---|---|
| `MinHearts` | 10 | Hearts with your spouse needed for any chore |
| `MaxChoresPerDay` | 3 | Chores done per day, at most |
| `SpouseDialogue` | true | Your spouse tells you what they did the first time you talk that day |
| `ShowHudMessages` | false | Also show a corner message for each chore |
| `BirthdayGiftFriendship` | 80 | Friendship points the birthday villager gains |
| `Chores.<Chore>.Enabled` | true | Turn a chore on or off |
| `Chores.<Chore>.DailyChance` | varies | Chance from 0 to 1 that the chore is tried each morning |

Chores are tried in a random order that is fixed for each day and save, so reloading a day gives the same result.

## Console command

`hometogether_run [all|<chore>]` runs chores right away, ignoring chances and the daily limit. Useful for testing your setup.

## Compatibility

- Stardew Valley 1.6+ and SMAPI 4.0+.
- No Harmony patches.
- Multiplayer: only the host runs chores, for the host's spouse. Farmhands' spouses do nothing extra yet.
- Generic Mod Config Menu is optional.

## Build

Requires the .NET SDK (6 or newer). The build finds the game folder, copies the mod into `Mods` and writes a release zip to `HomeTogether/bin/<Configuration>/net6.0/`.

```
cd HomeTogether
dotnet build -c Release
```

## Testing

`tools/DevHarness` is a separate, test-only mod that prepares a farm, runs the chores and prints PASS/FAIL for each one. See its README. It is not part of the release.

## License

MIT
