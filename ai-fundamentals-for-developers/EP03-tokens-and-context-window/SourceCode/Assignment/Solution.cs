using System;

public static class DocumentBudget
{
    public static long RemainingForDocuments(int contextWindow, int instructions, int question, int history, int reservedOutput)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(contextWindow);
        ArgumentOutOfRangeException.ThrowIfNegative(instructions);
        ArgumentOutOfRangeException.ThrowIfNegative(question);
        ArgumentOutOfRangeException.ThrowIfNegative(history);
        ArgumentOutOfRangeException.ThrowIfNegative(reservedOutput);
        return (long)contextWindow - instructions - question - history - reservedOutput;
    }
}
