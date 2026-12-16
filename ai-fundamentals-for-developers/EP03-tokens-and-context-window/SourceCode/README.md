# EP03 — Token Budget Calculator
Requires .NET 10 SDK. No AI API key or paid API call is required.

```powershell
dotnet build TokenBudget.slnx
dotnet run --project Demo --no-build -- 1000
dotnet run --project Demo --no-build -- 6000
dotnet run --project Demo --no-build -- 8000
dotnet run --project Demo --no-build -- 9000
dotnet test TokenBudget.slnx --no-build
```
Expected remaining: 7000, 2000, 0, -1000; status WITHIN_BUDGET for first three, OVER_BUDGET for last.
The program defaults to 1000. For the video, edit only the inputTokens initializer and use `dotnet run --project Demo` without arguments (rebuilds after each edit). Four exact source snapshots are under ../Storyboard/CodeSnapshots/. The library is shared by demo and tests. Tests are 10 cases (6 valid + 4 invalid). The user-provided local verification screenshot reports successful builds, four argument runs, four exact snapshots and tests. The raw TRX and transcript were not independently reviewed for this repository.

This is a hypothetical budgeting model, not a tokenizer or provider guarantee. Inputs must include provider-specific overhead where appropriate; reserve reasoning/output as required and separately enforce model output limits. No actual API request is sent.
