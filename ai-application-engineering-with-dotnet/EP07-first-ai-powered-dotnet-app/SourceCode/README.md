# DEV COMPASS | EP07 — Connecting AI to .NET

This .NET 10 console lesson demonstrates a provider-neutral AI support-ticket workflow using a **deterministic offline HTTP mock**. It does not run a model, contact a provider, use a key, send private data, generate a real support reply, or implement a production provider contract. The fixture response is a draft for illustration, not an instruction to automatically reply to a customer. The exact API contract will depend on the provider in a later episode.

## Prerequisites

- .NET 10 SDK (10.0.100 or compatible higher .NET 10 feature band; see global.json).
- Internet access for the initial test-package restore from NuGet if packages are uncached. The app itself performs no network request: the custom primary HTTP handler terminates every request in memory.
- An editor such as VS Code with a C# extension (optional).
- From the directory containing DEV_COMPASS_EP07.slnx:

```bash
dotnet restore DEV_COMPASS_EP07.slnx
dotnet build DEV_COMPASS_EP07.slnx --no-restore
dotnet run --project DevCompass.EP07 --no-build --no-restore -- success
dotnet run --project DevCompass.EP07 --no-build --no-restore -- unavailable
dotnet run --project DevCompass.EP07 --no-build --no-restore -- cancel
dotnet test DEV_COMPASS_EP07.slnx --no-build --no-restore
```

The controlled unavailable path intentionally returns **exit code 1** (this is the expected demonstration, not a build failure). The explicit demonstration of caller cancellation returns 0 because it completed as designed; a normal app may choose a different exit-code convention. An unknown mode returns 2.

## Expected terminal output

| Case | Standard output | Exit |
|---|---|---:|
| success | DRAFT (offline mock): Use the password reset link on the sign-in page. | 0 |
| unavailable | Service unavailable; please try again later. | 1 |
| cancel | Request canceled by caller. | 0 |

## Architecture and teaching map

```text
Program (configuration, composition root and scenario)
   -> SupportTicketAssistant (application responsibility)
       -> IAiService (provider-independent boundary)
           -> AiClient (HTTP/JSON adapter, status/body validation)
               -> HttpClient
                   -> MockAiHandler (in-memory fixture)
```

- `Program.cs`: Generic Host reads the configuration in appsettings.json; sets a typed client and in-memory primary handler, composes the service, issues the request and maps controlled failures to messages. No actual hosted background application is started.
- `SupportTicketAssistant.cs`: constructs the synthetic task instruction and delegates through the interface. It does not know HTTP details or the mock used by the application.
- `IAiService.cs`: contract and minimal request/response records; typed data maps to JSON, but is not a complete model-provider contract.
- `AiClient.cs`: builds a POST and serializes the request, forwards cancellation, checks HTTP status, parses success JSON, rejects malformed or missing/blank text, disposes HTTP request/response. Generic error messages avoid leaking raw response content.
- `MockAiHandler.cs`: intercepts all requests, rejects unexpected method/host/path, returns prewritten 200/503 responses, or signals the caller that the cancellable wait started. No forwarding handler is used.
- `DemoScenario.cs`: selects deterministic cases.
- `appsettings.json`: deliberately non-real base address, no secrets. A real provider endpoint, authentication and model-specific JSON are deliberately outside EP07.

## Demonstrated contract

POST https://demo.invalid/demo/respond
Content-Type: application/json

```json
{"instruction":"Suggest a short support reply","message":"I forgot my demo account password."}
```

Synthetic HTTP 200:

```json
{"text":"Use the password reset link on the sign-in page."}
```

The 503 mock deliberately sends no usable reply. It is an error, not a signal to invent an answer. EP07 does not retry. EP07 cancellation is a caller-requested operation, distinct from an HTTP 503 and from a provider-side timeout. The basic successful-body guard is not comprehensive schema/business validation (later episode).

## Verification

```powershell
# Run from this directory in PowerShell, where organizational policy permits.
.\Verify-EP07.ps1
```

If the trusted locally-inspected script was downloaded and Windows blocks it, follow your organization's policy (for example, unblock this particular file) rather than weakening machine-wide execution policy. `Verification/` contains the recorded environment and actual run/test results and the source manifest. `Assignment/` and `Bonus/` hold optional practice material, separate from the canonical source displayed in the lesson. The base solution remains small.

## Production boundaries

No provider is authenticated or benchmarked. A real integration needs environment-appropriate secret management, real endpoint and model contract, validated output, cost/timeout policies, privacy checks, observability and resilience. No PII is used here; do not substitute real account/password data. Do not log raw support text, raw responses, auth headers or secrets. This is an educational starter, not production-ready customer automation.
