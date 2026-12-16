using Xunit;

public class GreedySelectionTests
{
    [Theory]
    [InlineData(0.75, 0.15, 0.10, "code")]
    [InlineData(0.20, 0.70, 0.10, "tests")]
    [InlineData(0.10, 0.20, 0.70, "documentation")]
    public void SelectsHighestProbability(double code, double tests, double docs, string expected)
    {
        var probabilities = new Dictionary<string, double>
        {
            ["code"] = code,
            ["tests"] = tests,
            ["documentation"] = docs
        };
        Assert.Equal(expected, probabilities.OrderByDescending(x => x.Value).First().Key);
    }
}
