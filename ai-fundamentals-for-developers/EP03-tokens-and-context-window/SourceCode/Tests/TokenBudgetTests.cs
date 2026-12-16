using DevCompass.EP03;
using Xunit;

public class TokenBudgetTests
{
    [Theory]
    [InlineData(10000, 1000, 2000, 7000L)]
    [InlineData(10000, 6000, 2000, 2000L)]
    [InlineData(10000, 8000, 2000, 0L)]
    [InlineData(10000, 9000, 2000, -1000L)]
    [InlineData(10000, 0, 0, 10000L)]
    [InlineData(1, int.MaxValue, int.MaxValue, -4294967293L)]
    public void ComputesRemaining(int context, int input, int output, long expected)
        => Assert.Equal(expected, TokenBudget.Remaining(context, input, output));

    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(-1, 1, 1)]
    [InlineData(10000, -1, 1)]
    [InlineData(10000, 1, -1)]
    public void RejectsInvalidArguments(int context, int input, int output)
        => Assert.Throws<ArgumentOutOfRangeException>(() => TokenBudget.Remaining(context, input, output));
}
