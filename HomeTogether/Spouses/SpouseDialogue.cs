using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace HomeTogether.Spouses;

public sealed class SpouseDialogue
{
    private const string AssetNameFormat = "Mods/{0}/Dialogue";
    private const string ChoreLineKey = "ChoreLine";
    private const string ChoreLineTemplate = "{0}";
    private const int FirstToSay = 0;
    private const int StardropFriendshipPoints = 3125;
    private const string StardropMail = "CF_Spouse";

    public SpouseDialogue(IManifest manifest)
    {
        Name = string.Format(AssetNameFormat, manifest.UniqueID);
    }

    public string Name { get; }

    public void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo(Name))
            return;

        e.LoadFrom(() => new Dictionary<string, string> { [ChoreLineKey] = ChoreLineTemplate }, AssetLoadPriority.Exclusive);
    }

    public void SayFirst(Farmer farmer, NPC spouse, string text)
    {
        if (GivesStardropOnNextTalk(farmer, spouse))
        {
            spouse.CurrentDialogue.Push(new Dialogue(spouse, null, text));
            return;
        }

        spouse.shouldSayMarriageDialogue.Value = true;
        spouse.currentMarriageDialogue.Insert(FirstToSay, new MarriageDialogueReference(Name, ChoreLineKey, false, text));
    }

    public void OnSaving(object? sender, SavingEventArgs e)
    {
        foreach (Farmer farmer in Game1.getAllFarmers())
            farmer.getSpouse()?.currentMarriageDialogue.RemoveWhere(IsChoreLine);
    }

    private static bool GivesStardropOnNextTalk(Farmer farmer, NPC spouse) =>
        farmer.friendshipData.TryGetValue(spouse.Name, out Friendship? friendship)
        && friendship.Points >= StardropFriendshipPoints
        && !farmer.mailReceived.Contains(StardropMail);

    private bool IsChoreLine(MarriageDialogueReference reference) => reference.DialogueFile == Name;
}
