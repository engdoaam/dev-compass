using System.Globalization;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var documents = new (string Name, double[] Vector)[]
{
    ("Password reset", [1, 0]),
    ("Billing", [0, 1]),
    ("Account recovery", [0.8, 0.6])
};
double[] query = args.Contains("billing") ? [0, 1] : [1, 0];
if (args.Contains("--test"))
{
    Check(Math.Abs(Cosine([1, 0], [1, 0]) - 1) < 1e-9);
    Check(Math.Abs(Cosine([1, 0], [0, 1])) < 1e-9);
    Check(Math.Abs(Cosine([1, 0], [-1, 0]) + 1) < 1e-9);
    Reject(() => Cosine([0, 0], [1, 0]));
    Reject(() => Cosine([1], [1, 0]));
    Console.WriteLine("All assertions passed.");
    return;
}

var ranked = documents
    .Select(d => (d.Name, Score: Cosine(query, d.Vector)))
    .OrderByDescending(d => d.Score)
    .ThenBy(d => d.Name, StringComparer.Ordinal);
foreach (var item in ranked)
    Console.WriteLine($"{item.Name}: {item.Score:F2}");

static double Cosine(double[] a, double[] b)
{
    if (a.Length == 0 || a.Length != b.Length ||
        a.Any(x => !double.IsFinite(x)) || b.Any(x => !double.IsFinite(x)))
        throw new ArgumentException("Invalid vector.");
    double dot = a.Zip(b, (x, y) => x * y).Sum();
    double normA = Math.Sqrt(a.Sum(x => x * x));
    double normB = Math.Sqrt(b.Sum(x => x * x));
    if (normA == 0 || normB == 0)
        throw new ArgumentException("Zero vector.");
    return dot / (normA * normB);
}
static void Check(bool condition)
{
    if (!condition) throw new Exception("Assertion failed.");
}
static void Reject(Func<double> call)
{
    try { call(); } catch (ArgumentException) { return; }
    throw new Exception("Expected rejection.");
}
