using HomeTogether.Spouses;
using StardewModdingAPI;
using StardewValley;

namespace HomeTogether.Requests;

public sealed class ChoreRequestMenu
{
    private const int ChoresPerPage = 5;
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

    private void ShowPage(NPC spouse, int page)
    {
        List<ChoreId> offered = ChoreCatalog.All
            .Where(chore => config().SettingsFor(chore.Id).Enabled && chore.CanBeAskedForTomorrow(Game1.player, spouse))
            .Select(chore => chore.Id)
            .ToList();
        if (offered.Count == 0)
            return;

        List<Response> responses = offered
            .Skip(page * ChoresPerPage)
            .Take(ChoresPerPage)
            .Select(id => new Response(id.ToString(), T($"config.chore.{id}")))
            .ToList();

        if ((page + 1) * ChoresPerPage < offered.Count)
            responses.Add(new Response(MoreAnswer + PageSeparator + (page + 1), T("request.more")));

        responses.Add(new Response(NotNowAnswer, T("request.not-now")));

        string question = translations.Get("request.question", new Dictionary<string, string> { [SpouseToken] = spouse.displayName }).ToString();
        Game1.currentLocation.createQuestionDialogue(question, responses.ToArray(), (who, answer) => OnAnswer(who, spouse, answer));
    }

    private void OnAnswer(Farmer farmer, NPC spouse, string answer)
    {
        if (answer.StartsWith(MoreAnswer + PageSeparator) && int.TryParse(answer[(MoreAnswer.Length + PageSeparator.Length)..], out int page))
        {
            DelayedAction.functionAfterDelay(() => ShowPage(spouse, page), 0);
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
