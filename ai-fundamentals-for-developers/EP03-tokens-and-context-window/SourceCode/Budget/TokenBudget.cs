namespace DevCompass.EP03;

public static class TokenBudget
{
    public static long Remaining(int contextWindow, int inputTokens, int reservedOutput)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(contextWindow);
        ArgumentOutOfRangeException.ThrowIfNegative(inputTokens);
        ArgumentOutOfRangeException.ThrowIfNegative(reservedOutput);

        return (long)contextWindow - inputTokens - reservedOutput;
    }
}
