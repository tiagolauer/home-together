using HomeTogether.Spouses;
using StardewModdingAPI;
using StardewValley;
using StardewValley.BellsAndWhistles;

namespace HomeTogether.Requests;

public sealed class ChoreRequestMenu
{
    private const int MaxChoresPerPage = 5;
    private const int MinChoresPerPage = 1;
    private const int MaxDialogueWidth = 1200;
    private const int DialogueSideMargin = 64;
    private const int DialogueBottomMargin = 64;
    private const int DialogueTopMargin = 32;
    private const int TextWidthPadding = 16;
    private const int ResponseSpacing = 16;
    private const int QuestionPadding = 40;
    private const string MoreAnswer = "more";
    private const string NotNowAnswer = "cancel";
    private const string PageSeparator = ":";
    private const string SpouseToken = "spouse";

    private readonly ITranslationHelper translations;
    private readonly IMonitor monitor;
    private readonly Func<ModConfig> config;
    private readonly Func<NPC, SpouseProfile> profileFor;

    public ChoreRequestMenu(ITranslationHelper translations, IMonitor monitor, Func<ModConfig> config, Func<NPC, SpouseProfile> profileFor)
    {
        this.translations = translations;
        this.monitor = monitor;
        this.config = config;
        this.profileFor = profileFor;
    }

    public void Open(NPC spouse)
    {
        ChoreRequestStore.MarkAsked(Game1.player, spouse);
        ShowPage(spouse, 0);
    }

    private void ShowPage(NPC spouse, int first)
    {
        List<ChoreId> offered = ChoreCatalog.All
            .Where(chore => config().SettingsFor(chore.Id).Enabled && chore.CanBeAskedForTomorrow(Game1.player, spouse))
            .Select(chore => chore.Id)
            .ToList();
        if (offered.Count == 0)
            return;

        int start = Math.Clamp(first, 0, offered.Count - 1);
        string question = translations.Get("request.question", new Dictionary<string, string> { [SpouseToken] = spouse.displayName }).ToString();
        int width = DialogueWidth();
        Response[] responses = Enumerable.Range(MinChoresPerPage, MaxChoresPerPage - MinChoresPerPage + 1)
            .Reverse()
            .Select(count => PageResponses(offered, start, count))
            .FirstOrDefault(page => Fits(question, page, width))
            ?? PageResponses(offered, start, MinChoresPerPage);

        GameLocation location = Game1.currentLocation;
        location.lastQuestionKey = null;
        location.afterQuestion = (who, answer) => OnAnswer(who, spouse, answer);
        Game1.drawObjectQuestionDialogue(question, responses, width);
    }

    private Response[] PageResponses(IReadOnlyList<ChoreId> offered, int start, int count)
    {
        List<Response> responses = offered
            .Skip(start)
            .Take(count)
            .Select(id => new Response(id.ToString(), T($"config.chore.{id}")))
            .ToList();

        int next = start + count;
        if (next < offered.Count)
            responses.Add(new Response(MoreAnswer + PageSeparator + next, T("request.more")));

        responses.Add(new Response(NotNowAnswer, T("request.not-now")));
        return responses.ToArray();
    }

    private static int DialogueWidth() => Math.Min(MaxDialogueWidth, Game1.uiViewport.Width - DialogueSideMargin * 2);

    private static bool Fits(string question, IEnumerable<Response> responses, int width)
    {
        int textWidth = width - TextWidthPadding;
        int height = SpriteText.getHeightOfString(question, textWidth)
            + responses.Sum(response => SpriteText.getHeightOfString(response.responseText, textWidth) + ResponseSpacing)
            + QuestionPadding;

        return height <= Game1.uiViewport.Height - DialogueBottomMargin - DialogueTopMargin;
    }

    private void OnAnswer(Farmer farmer, NPC spouse, string answer)
    {
        if (answer.StartsWith(MoreAnswer + PageSeparator) && int.TryParse(answer[(MoreAnswer.Length + PageSeparator.Length)..], out int next))
        {
            DelayedAction.functionAfterDelay(() => ShowPage(spouse, next), 0);
            return;
        }

        if (answer == NotNowAnswer)
        {
            ChoreRequestStore.StopAskingToday(farmer);
            return;
        }

        if (!Enum.TryParse(answer, out ChoreId id))
            return;

        SpouseProfile profile = profileFor(spouse);
        bool accepted = RequestJudge.Accepts(farmer, spouse, id, profile, config());
        monitor.Log($"Asked {spouse.Name} to do {id} tomorrow: {(accepted ? "accepted" : "refused")}.", LogLevel.Debug);

        if (accepted)
            ChoreRequestStore.Accept(farmer, id, spouse);

        string line = (accepted ? profile.PickAccept(Game1.random) : profile.PickRefuse(Game1.random))
            ?? T(accepted ? "request.accept" : "request.refuse");

        DelayedAction.functionAfterDelay(() => Game1.DrawDialogue(new Dialogue(spouse, null, line)), 0);
    }

    private string T(string key) => translations.Get(key).ToString();
}
