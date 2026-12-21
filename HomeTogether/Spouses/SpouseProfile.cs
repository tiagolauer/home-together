namespace HomeTogether.Spouses;

public sealed class SpouseProfile
{
    private const double NeutralWeight = 1;

    private readonly IReadOnlyDictionary<ChoreId, double> weights;
    private readonly IReadOnlyList<string> intros;
    private readonly IReadOnlyDictionary<ChoreId, IReadOnlyList<string>> choreLines;

    public SpouseProfile(
        IReadOnlyDictionary<ChoreId, double> weights,
        IReadOnlyList<string> intros,
        IReadOnlyDictionary<ChoreId, IReadOnlyList<string>> choreLines)
    {
        this.weights = weights;
        this.intros = intros;
        this.choreLines = choreLines;
    }

    public static SpouseProfile Neutral { get; } = new(
        new Dictionary<ChoreId, double>(),
        Array.Empty<string>(),
        new Dictionary<ChoreId, IReadOnlyList<string>>());

    public double WeightFor(ChoreId id) => weights.TryGetValue(id, out double weight) ? weight : NeutralWeight;

    public string? PickIntro(Random random) => Pick(intros, random);

    public string? PickChoreLine(ChoreId id, Random random) =>
        choreLines.TryGetValue(id, out IReadOnlyList<string>? lines) ? Pick(lines, random) : null;

    private static string? Pick(IReadOnlyList<string> options, Random random) =>
        options.Count == 0 ? null : options[random.Next(options.Count)];
}
