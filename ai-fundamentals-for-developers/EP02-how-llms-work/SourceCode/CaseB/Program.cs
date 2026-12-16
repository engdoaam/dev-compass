var probabilities = new Dictionary<string, double>
{
    ["code"] = 0.20,
    ["tests"] = 0.70,
    ["documentation"] = 0.10
};

var nextToken = probabilities
    .OrderByDescending(x => x.Value)
    .First().Key;

Console.WriteLine($"The developer writes {nextToken}");
