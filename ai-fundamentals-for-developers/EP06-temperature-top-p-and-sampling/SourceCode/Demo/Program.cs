using System.Globalization;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
string[] tokens = ["code", "tests", "documentation", "reports"];
double[] logits = [3, 2, 1, 0];
double temperature = args.Contains("cold") ? 0.5 : args.Contains("hot") ? 2 : 1;
double topP = 0.8;
int sampleCount = 100;
var rng = new Random(42);
if (args.Length == 3)
{
    temperature = double.Parse(args[0], CultureInfo.InvariantCulture);
    topP = double.Parse(args[1], CultureInfo.InvariantCulture);
    sampleCount = int.Parse(args[2], CultureInfo.InvariantCulture);
    if (sampleCount <= 0) throw new ArgumentOutOfRangeException(nameof(sampleCount));
}
if (args.Contains("--test"))
{
    Check(Math.Abs(Softmax(logits, 1).Sum() - 1) < 1e-9);
    Check(TopPSampler(Softmax(logits, 1), .8).Length == 2);
    Check(TopPSampler(Softmax(logits, .5), .8).Length == 1);
    Check(TopPSampler(Softmax(logits, 2), .8).Length == 3);
    Check(TopPSampler(Softmax([0, 0, 0, 0], 1), .5).Length == 2);
    Check(TopPSampler(Softmax(logits, 1), 1).Length == 4);
    Check(Math.Abs(TopPSampler(Softmax(logits, 1), .8).Sum(x => x.Probability) - 1) < 1e-9);
    Check(TokenSampler(TopPSampler(Softmax(logits, 1), .8), .9) == 1);
    Check(TokenSampler(TopPSampler(Softmax(logits, .5), .8), .9) == 0);
    Check(TopPSampler(Softmax([0, 0, 0, 0], 1), .5)
        .Select(x => x.Index).SequenceEqual([0, 1]));
    Reject(() => Softmax(logits, 0));
    Reject(() => TopPSampler(Softmax(logits, 1), 0));
    Reject(() => TopPSampler(Softmax(logits, 1), 1.1));
    Reject(() => TokenSampler(TopPSampler(Softmax(logits, 1), .8), 1));
    Console.WriteLine("All assertions passed.");
    return;
}

var probabilities = Softmax(logits, temperature);
Console.WriteLine($"Temperature: {temperature:F1}, Top-P: {topP:F1}");
Console.WriteLine("Original: " + string.Join(", ", probabilities.Select(p => p.ToString("F3"))));
var candidates = TopPSampler(probabilities, topP);
foreach (var item in candidates)
    Console.WriteLine($"{tokens[item.Index]}: {item.Probability:P2}");
var counts = new int[tokens.Length];
for (int i = 0; i < sampleCount; i++)
    counts[TokenSampler(candidates, rng.NextDouble())]++;
Console.WriteLine($"Samples ({sampleCount}, seed 42):");
foreach (var item in candidates)
    Console.WriteLine($"{tokens[item.Index]}: {counts[item.Index]}");

static double[] Softmax(double[] logits, double temperature)
{
    if (logits.Length == 0 || logits.Any(x => !double.IsFinite(x)) ||
        !double.IsFinite(temperature) || temperature <= 0)
        throw new ArgumentException("Invalid logits or temperature.");
    double max = logits.Max();
    var weights = logits.Select(x => Math.Exp((x - max) / temperature)).ToArray();
    return weights.Select(w => w / weights.Sum()).ToArray();
}

static (int Index, double Probability)[] TopPSampler(double[] probabilities, double p)
{
    if (!double.IsFinite(p) || p <= 0 || p > 1)
        throw new ArgumentException("Invalid top-p.");
    var sorted = probabilities.Select((value, index) => (Index: index, Probability: value))
        .OrderByDescending(x => x.Probability).ThenBy(x => x.Index);
    var kept = new List<(int Index, double Probability)>();
    double sum = 0;
    foreach (var item in sorted)
    {
        kept.Add(item);
        sum += item.Probability;
        if (p < 1 && sum >= p) break;
    }
    return kept.Select(x => (x.Index, x.Probability / sum)).ToArray();
}
static int TokenSampler((int Index, double Probability)[] candidates, double draw)
{
    if (!double.IsFinite(draw) || draw < 0 || draw >= 1)
        throw new ArgumentException("Invalid draw.");
    double cumulative = 0;
    foreach (var item in candidates)
    {
        cumulative += item.Probability;
        if (draw < cumulative) return item.Index;
    }
    return candidates[^1].Index;
}
static void Check(bool condition)
{
    if (!condition) throw new Exception("Assertion failed.");
}

static void Reject(Action action)
{
    try { action(); } catch (ArgumentException) { return; }
    throw new Exception("Expected rejection.");
}
