namespace HomeTogether.Spouses;

public sealed class SpouseProfile
{
    private const double NeutralWeight = 1;

    private readonly IReadOnlyDictionary<ChoreId, double> weights;
    private readonly IReadOnlyList<string> intros;
    private readonly IReadOnlyDictionary<ChoreId, IReadOnlyList<string>> choreLines;
    private readonly IReadOnlyList<string> accepts;
    private readonly IReadOnlyList<string> refusals;

    public SpouseProfile(
        IReadOnlyDictionary<ChoreId, double> weights,
        IReadOnlyList<string> intros,
        IReadOnlyDictionary<ChoreId, IReadOnlyList<string>> choreLines,
        IReadOnlyList<string> accepts,
        IReadOnlyList<string> refusals)
    {
        this.weights = weights;
        this.intros = intros;
        this.choreLines = choreLines;
        this.accepts = accepts;
        this.refusals = refusals;
    }

    public static SpouseProfile Neutral { get; } = new(
        new Dictionary<ChoreId, double>(),
        Array.Empty<string>(),
        new Dictionary<ChoreId, IReadOnlyList<string>>(),
        Array.Empty<string>(),
        Array.Empty<string>());

    public double WeightFor(ChoreId id) => weights.TryGetValue(id, out double weight) ? weight : NeutralWeight;

    public string? PickIntro(Random random) => Pick(intros, random);

    public string? PickAccept(Random random) => Pick(accepts, random);

    public string? PickRefuse(Random random) => Pick(refusals, random);

    public string? PickChoreLine(ChoreId id, Random random) =>
        choreLines.TryGetValue(id, out IReadOnlyList<string>? lines) ? Pick(lines, random) : null;

    private static string? Pick(IReadOnlyList<string> options, Random random) =>
        options.Count == 0 ? null : options[random.Next(options.Count)];
}
