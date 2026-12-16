# EP02 — Greedy decoding in C#

.NET 10 console projects, verified on the user's machine. These are frozen source files: the two demonstrations differ only in the input probabilities. The video uses an IDE simulation of the locally verified examples. The candidate strings and probabilities are illustrative, not tokenizer outputs or actual model probabilities.

```powershell
dotnet build GreedyDecoding.slnx
dotnet run --project CaseA
dotnet run --project CaseB
dotnet test GreedyDecoding.slnx
```

Expected output: `The developer writes code` for Case A; `The developer writes tests` for Case B. See the QA verification file for SHA256 and three passing tests.

## Assignment
Change the probabilities to code=0.10, tests=0.20, documentation=0.70. Predict the result before running. Use a separate working copy to preserve the verified baseline.

## Solution
`OrderByDescending(x => x.Value).First().Key` selects `documentation`; the expected output is `The developer writes documentation`. The existing unit test covers this case. Real systems must validate inputs and handle empty candidates and tie policies explicitly.

## Bonus challenge
A support bot invents a returns policy. Lower temperature alone cannot guarantee correctness. Retrieve current authorized policy sources, ground responses in those sources, validate claims, abstain when evidence is missing, and evaluate on a labeled policy question set.
