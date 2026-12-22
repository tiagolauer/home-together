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
| FillPetBowl | Fills the pet's water bowl | The bowl is already full, or you have no pet |
| WaterSlimes | Fills the water spots in slime hutches | All spots are already full |
| RepairFences | Restores worn fences (below half their health) to full health | No fence is worn |
| MakeBreakfast | Leaves a breakfast dish in the fridge | The house has no kitchen yet, or the fridge is full |
| BirthdayGift | Brings a present to the villager whose birthday is today (once per day) | No birthday, it is the spouse's own, you have not met them, or a present was already brought today |
| CollectAnimalProducts *(off by default)* | Picks up eggs and other products from the coop floor, milks and shears the animals, and stores everything in a chest inside the same building | The building has no chest, the chest is full, or it has an Auto-Grabber |
| ClearDebris *(off by default)* | Removes up to `DebrisPerDay` weeds, plain stones and twigs from the farm. Ore nodes, geodes and other special rocks are left alone. You get no fiber or stone from them | Nothing to clear |
| RefillCrabPots *(off by default)* | Puts bait in empty crab pots anywhere, using regular Bait from chests on your farm (never Deluxe, Magic or targeted bait) | The pot's owner has the Luremaster profession, no pot is empty, or there is no regular Bait in your farm chests |

The last three are off by default because they overlap with automation mods such as Automate, and they make the game easier. Turn them on in the config if you want them.

Your spouse only helps when they are home (in the farmhouse or on the farm) and you have at least `MinHearts` hearts with them.

## Spouse personalities

Each vanilla spouse has their own way of helping. Leah waters the crops more often, Maru loves fixing fences, Shane is always with the animals, and Krobus takes care of the slimes. Sam never makes breakfast because he can't cook, and Krobus never brings birthday presents because he stays away from villagers. They also tell you about it in their own words.

A preference multiplies the chance you set: `chance = DailyChance × weight`, capped at 100%. A weight of `1` changes nothing and `0` means that spouse never does the chore. Turn `SpousePreferences` off to use only your chances.

## Asking for help

After the first conversation of the day with your spouse, a question appears: *"Ask them to help with something tomorrow?"*, with the chores you have turned on. Your spouse says yes or no. More hearts make a yes more likely, a gift that day helps, and a spouse who dislikes that chore (weight below 1) is more likely to refuse. If they agree, that chore is done first the next morning, ignoring its daily chance. It still counts towards `MaxChoresPerDay`. If your spouse isn't home that morning, the request waits for the next day.

The answer for a given chore is fixed for the day, so reloading doesn't change it. Turn the question off with `AllowRequests`.

## Configuration

Edit `config.json` (created on first launch), or use [Generic Mod Config Menu](https://www.nexusmods.com/stardewvalley/mods/5098) if you have it installed.

| Setting | Default | Meaning |
|---|---|---|
| `MinHearts` | 10 | Hearts with a spouse needed before that spouse does any chore |
| `MaxChoresPerDay` | 3 | Chores done per day, at most, by the whole household |
| `AllSpousesHelp` | true | With a multi-spouse mod, every spouse at home can do chores. Off: only your main spouse helps |
| `SpouseDialogue` | true | Your spouse tells you what they did the first time you talk that day |
| `SpousePreferences` | true | Each spouse leans toward some chores and away from others |
| `AllowRequests` | true | After talking to your spouse, ask them to do one chore the next morning |
| `ShowHudMessages` | false | Also show a corner message for each chore |
| `BirthdayGiftFriendship` | 80 | Friendship points the birthday villager gains |
| `DebrisPerDay` | 10 | Weeds, stones and twigs cleared per day, at most |
| `Chores.<Chore>.Enabled` | true | Turn a chore on or off |
| `Chores.<Chore>.DailyChance` | varies | Chance from 0 to 1 that the chore is tried each morning |

Chores are tried in a random order that is fixed for each day and save, so reloading a day gives the same result.

## For content pack authors

Spouse preferences and lines live in the asset `Mods/Alaska.HomeTogether/Spouses`, so [Content Patcher](https://www.nexusmods.com/stardewvalley/mods/1915) can edit them. Use it to give a custom spouse (or a vanilla one) their own personality:

```json
{
  "Format": "2.0.0",
  "Changes": [
    {
      "Action": "EditData",
      "Target": "Mods/Alaska.HomeTogether/Spouses",
      "Entries": {
        "MyCustomSpouse": {
          "ChoreWeights": { "WaterCrops": 2, "RepairFences": 0 },
          "Intro": [ "Morning! I {chores}.$h" ],
          "Chores": {
            "WaterCrops": [ "watered every last crop", "gave the crops a drink" ]
          }
        }
      }
    }
  ]
}
```

- The key is the NPC's internal name. The `Default` entry is used for anything a spouse leaves out, field by field and chore by chore.
- `ChoreWeights`: chore name to weight. Missing chores use `1`.
- `Intro`: whole lines; one is picked at random. `{chores}` becomes the list of chores done; a line without it says nothing about the chores. Portrait commands like `$h` go here, at the end.
- `Chores`: chore name to one or more short past-tense phrases that fit inside the intro. `MakeBreakfast` can use `{dish}` and `BirthdayGift` can use `{npc}`.
- Use single braces (`{chores}`): Content Patcher reads `{{...}}` as its own tokens and rejects the patch.
- Chore names: `WaterCrops`, `FeedAnimals`, `PetAnimals`, `FillPetBowl`, `WaterSlimes`, `RepairFences`, `MakeBreakfast`, `BirthdayGift`, `CollectAnimalProducts`, `ClearDebris`, `RefillCrabPots`. `CollectAnimalProducts`, `ClearDebris` and `RefillCrabPots` can use `{count}`.
- `Accept` and `Refuse`: whole lines your spouse says when you ask for help and they agree or refuse.
- Conditions such as hearts, season or weather go in Content Patcher's `When`.
- Mistakes (an unknown chore, a negative weight) show as a warning in the SMAPI log the first time that spouse helps or is asked for help, and the default is used instead.

The asset is read once each morning, so conditional edits take effect the next day.

## Translations

The mod speaks every language the game supports: English, Portuguese, Spanish, German, French, Italian, Russian, Chinese, Japanese, Korean, Turkish and Hungarian. All text, including each spouse's lines, lives in `HomeTogether/i18n`.

To fix or add a translation, copy `i18n/default.json` to `i18n/<language code>.json`, translate the values and keep the keys, the `{{tokens}}` and the dialogue commands such as `$h`. `dialogue.separator` and `dialogue.and` are used exactly as written, spaces included, to join the list of chores (for example `", "` and `" and "` in English, `"、"` and `"と"` in Japanese). Open an issue or a pull request with the file.

## Console command

`hometogether_run [all|<chore>]` runs chores right away, ignoring chances and the daily limit. Useful for testing your setup.

`hometogether_ask [<spouse>]` opens the ask-for-help question right away, without talking to your spouse. Without a name it asks your main spouse.

## Compatibility

- Stardew Valley 1.6+ and SMAPI 4.0+.
- No Harmony patches.
- Multiplayer: every online player married to an NPC gets help from their own spouse. The host runs the chores and each player sees their spouse's line and corner messages in their own language, so every player needs the mod. Farm-wide chores (watering, animals, fences...) are shared: whichever spouse gets there first does them. Birthday presents are only brought by the host's spouse, because friendship belongs to each player's own game. Each player asks their own spouse for help. The question follows each player's own settings, but the host's settings (such as `MinHearts` and `MaxChoresPerDay`) decide which chores actually run. Split-screen has not been tested.
- Generic Mod Config Menu is optional.
- Multi-spouse mods (tested with PolyamorySweet 1.6.1): every spouse who is at home with enough hearts can help, and each one tells you what they did. The daily limit is for the whole household, so more spouses share the same number of chores. Your main spouse is the one the game treats as your spouse (with PolyamorySweet, the primary one). Turn `AllSpousesHelp` off to have only the main spouse help, as in 2.1. You can ask any of them for help: after a refusal you can ask another spouse, but once a request is accepted, or you answer "Not now", nobody asks again that day. A request waits while the asked spouse is away and is dropped if they can no longer help. The game's own spouse chores (such as watering or feeding the pet) still happen as usual and may overlap with these.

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
