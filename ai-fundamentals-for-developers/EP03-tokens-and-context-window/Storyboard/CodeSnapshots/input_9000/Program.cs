using DevCompass.EP03;

int contextWindow = 10_000;
int inputTokens = 9_000;
int reservedOutput = 2_000;

if (args.Length > 0)
    inputTokens = int.Parse(args[0]);

long remaining = TokenBudget.Remaining(
    contextWindow, inputTokens, reservedOutput);

Console.WriteLine($"Remaining: {remaining} tokens");
Console.WriteLine(remaining < 0 ? "OVER_BUDGET" : "WITHIN_BUDGET");
