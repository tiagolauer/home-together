using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.Menus;

namespace HomeTogether.Spouses;

public sealed class SpouseDialogue
{
    private const string AssetNameFormat = "Mods/{0}/Dialogue";
    private const string ChoreLineKey = "ChoreLine";
    private const string ChoreLineTemplate = "{0}";
    private const int FirstToSay = 0;
    private const int StardropFriendshipPoints = 3125;
    private const string StardropMail = "CF_Spouse";
    private const string TranslationKeyFormat = "{0}:{1}";

    private readonly PerScreen<Dictionary<string, string>> unsaidLines = new(() => new Dictionary<string, string>());

    public SpouseDialogue(IManifest manifest)
    {
        Name = string.Format(AssetNameFormat, manifest.UniqueID);
        LineTranslationKey = string.Format(TranslationKeyFormat, Name, ChoreLineKey);
    }

    public string Name { get; }

    private string LineTranslationKey { get; }

    public void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo(Name))
            return;

        e.LoadFrom(() => new Dictionary<string, string> { [ChoreLineKey] = ChoreLineTemplate }, AssetLoadPriority.Exclusive);
    }

    public void SayFirst(Farmer farmer, NPC spouse, string text)
    {
        unsaidLines.Value[spouse.Name] = text;
        if (!IsWaitingToBeSaid(spouse))
            Queue(farmer, spouse, text);
    }

    public void OnOneSecondUpdateTicked(object? sender, OneSecondUpdateTickedEventArgs e)
    {
        if (unsaidLines.Value.Count == 0 || !Context.IsWorldReady || Game1.activeClickableMenu is DialogueBox)
            return;

        foreach ((string name, string text) in unsaidLines.Value)
        {
            NPC? spouse = Game1.getCharacterFromName(name);
            if (spouse is null || IsWaitingToBeSaid(spouse))
                continue;

            Queue(Game1.player, spouse, text);
        }
    }

    public void OnMenuChanged(object? sender, MenuChangedEventArgs e)
    {
        ForgetLineOf(e.NewMenu);
        ForgetLineOf(e.OldMenu);
    }

    public void OnDayEnding(object? sender, DayEndingEventArgs e) => unsaidLines.Value.Clear();

    public void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e) => unsaidLines.Value.Clear();

    public void OnSaving(object? sender, SavingEventArgs e)
    {
        Utility.ForEachVillager(villager =>
        {
            villager.currentMarriageDialogue.RemoveWhere(IsChoreLine);
            return true;
        });
    }

    private void Queue(Farmer farmer, NPC spouse, string text)
    {
        if (GivesStardropOnNextTalk(farmer, spouse))
        {
            spouse.CurrentDialogue.Push(new Dialogue(spouse, LineTranslationKey, text));
            return;
        }

        spouse.shouldSayMarriageDialogue.Value = true;
        spouse.currentMarriageDialogue.Insert(FirstToSay, new MarriageDialogueReference(Name, ChoreLineKey, false, text));
    }

    private void ForgetLineOf(IClickableMenu? menu)
    {
        if (menu is DialogueBox { characterDialogue: { TranslationKey: string key, speaker: NPC speaker } } && key == LineTranslationKey)
            unsaidLines.Value.Remove(speaker.Name);
    }

    private bool IsWaitingToBeSaid(NPC spouse) =>
        spouse.currentMarriageDialogue.Any(IsChoreLine)
        || spouse.CurrentDialogue.Any(dialogue => dialogue.TranslationKey == LineTranslationKey);

    private static bool GivesStardropOnNextTalk(Farmer farmer, NPC spouse) =>
        spouse.Name == farmer.spouse
        && farmer.friendshipData.TryGetValue(spouse.Name, out Friendship? friendship)
        && friendship.Points >= StardropFriendshipPoints
        && !farmer.mailReceived.Contains(StardropMail);

    private bool IsChoreLine(MarriageDialogueReference reference) => reference.DialogueFile == Name;
}
