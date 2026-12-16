var probabilities = new Dictionary<string, double>
{
    ["code"] = 0.75,
    ["tests"] = 0.15,
    ["documentation"] = 0.10
};

var nextToken = probabilities
    .OrderByDescending(x => x.Value)
    .First().Key;

Console.WriteLine($"The developer writes {nextToken}");
