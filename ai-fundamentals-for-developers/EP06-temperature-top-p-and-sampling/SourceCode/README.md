# EP06 — .NET 10 demo

From SourceCode:

```powershell
dotnet build EP06.slnx
dotnet run --project Demo -- normal
dotnet run --project Demo -- cold
dotnet run --project Demo -- hot
dotnet run --project Demo -- 2 0.8 1000
dotnet run --project Demo -- --test
```

See ExpectedOutputs.txt for verified console output. The --test command runs self-contained assertions; no xUnit project.

Illustrative logits, sampling independent draws with seed 42, not a complete LLM.
