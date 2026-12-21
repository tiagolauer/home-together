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

    private readonly PerScreen<string?> unsaidLine = new();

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
        unsaidLine.Value = text;
        if (!IsWaitingToBeSaid(spouse))
            Queue(farmer, spouse, text);
    }

    public void OnOneSecondUpdateTicked(object? sender, OneSecondUpdateTickedEventArgs e)
    {
        string? text = unsaidLine.Value;
        if (text is null || !Context.IsWorldReady || Game1.activeClickableMenu is DialogueBox)
            return;

        NPC? spouse = Game1.player.getSpouse();
        if (spouse is null || IsWaitingToBeSaid(spouse))
            return;

        Queue(Game1.player, spouse, text);
    }

    public void OnMenuChanged(object? sender, MenuChangedEventArgs e)
    {
        if (ShowsTheLine(e.NewMenu) || ShowsTheLine(e.OldMenu))
            unsaidLine.Value = null;
    }

    public void OnDayEnding(object? sender, DayEndingEventArgs e) => unsaidLine.Value = null;

    public void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e) => unsaidLine.Value = null;

    public void OnSaving(object? sender, SavingEventArgs e)
    {
        foreach (Farmer farmer in Game1.getAllFarmers())
            farmer.getSpouse()?.currentMarriageDialogue.RemoveWhere(IsChoreLine);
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

    private bool ShowsTheLine(IClickableMenu? menu) =>
        menu is DialogueBox { characterDialogue.TranslationKey: string key } && key == LineTranslationKey;

    private bool IsWaitingToBeSaid(NPC spouse) =>
        spouse.currentMarriageDialogue.Any(IsChoreLine)
        || spouse.CurrentDialogue.Any(dialogue => dialogue.TranslationKey == LineTranslationKey);

    private static bool GivesStardropOnNextTalk(Farmer farmer, NPC spouse) =>
        farmer.friendshipData.TryGetValue(spouse.Name, out Friendship? friendship)
        && friendship.Points >= StardropFriendshipPoints
        && !farmer.mailReceived.Contains(StardropMail);

    private bool IsChoreLine(MarriageDialogueReference reference) => reference.DialogueFile == Name;
}
