# EP05 — .NET 10 demo

From SourceCode:

```powershell
dotnet build EP05.slnx
dotnet run --project Demo -- valid
dotnet run --project Demo -- invalid
dotnet run --project Demo -- plain
dotnet run --project Demo -- --test
```

See ExpectedOutputs.txt for verified console output. The --test command runs self-contained assertions; no xUnit project.

Local response fixtures; no API call. Structural validation is not authorization or semantic correctness.
