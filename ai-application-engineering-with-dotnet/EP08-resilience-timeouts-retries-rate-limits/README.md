# DEV COMPASS | EP08 — Resilient AI-Powered .NET Applications
## Offline support-ticket assistant — .NET 10

This extends the EP07 application boundary: `SupportTicketAssistant -> IAiService -> AiClient -> HttpClient -> resilience pipeline -> terminal MockAiHandler`. Neither the mock nor the pipeline invokes an AI model or live provider. The URI and all ticket/reply strings are synthetic. No keys, billing, real tickets or provider schema are involved. The generated fixture text is an illustrative draft, not an authorization to reply to a customer.

### Run

Install a .NET 10 SDK (10.0.100 or a compatible later feature band as configured in global.json). The first NuGet restore needs access to the approved package feed; the running app requires no provider network.

```sh
dotnet restore DEV_COMPASS_EP08.slnx --locked-mode
dotnet build DEV_COMPASS_EP08.slnx --no-restore
dotnet run --project DevCompass.EP08 --no-build --no-restore -- success --replay-safe-mock
dotnet run --project DevCompass.EP08 --no-build --no-restore -- recover503 --replay-safe-mock
dotnet run --project DevCompass.EP08 --no-build --no-restore -- recover503
dotnet run --project DevCompass.EP08 --no-build --no-restore -- rate429 --replay-safe-mock
dotnet run --project DevCompass.EP08 --no-build --no-restore -- rate429-budget --replay-safe-mock
dotnet run --project DevCompass.EP08 --no-build --no-restore -- timeout --replay-safe-mock
dotnet run --project DevCompass.EP08 --no-build --no-restore -- cancel --replay-safe-mock
dotnet run --project DevCompass.EP08 --no-build --no-restore -- cancel-backoff --replay-safe-mock
dotnet test DEV_COMPASS_EP08.slnx --no-build --no-restore
```

The option `--replay-safe-mock` is an explicit opt-in **only** to repeat this offline fixture. Omit it to see the default no-replay comparison (the timeout strategies remain, the retry strategy does not get added). Never copy this flag or behavior to a live POST without contract-specific idempotency/replay guarantees and cost/side-effect considerations. A timeout does not prove processing failed. The dedicated entry point rejects any non-demo origin; the primary transport contains no forwarding handler.

### Policy and scope

- Outer handler budget **8 seconds**, followed by optional **2 retries** (at most 3 actual sends), followed by **2 seconds** per attempt. The order matters: retries re-enter the inner attempt timeout rather than reset the outer timeout.
- `HttpClient.Timeout` is infinite to avoid a competing implicit total limit. The supplied caller token is independent. This demo limits the *handler pipeline*, not the full end-to-end operation or subsequent body buffering, parse, validation and side effects. Real applications should define such an operation deadline separately. A timeout requires cooperation from a cancellable dependency; it is not proof that a remote operation stopped.
- Replay is disabled by default. With the explicit isolated mock flag only selected HTTP 503, 429 and inner `TimeoutRejectedException` qualify. The outer timeout sits outside retry and therefore is never replayed by it. This bounded policy deliberately excludes other 5xx, 408, transport exceptions, 400/401/403, caller cancellation and malformed 200 bodies. These categories are not universally retryable/nonretryable for all providers.
- Fallback starts at 500ms, exponential, jitter enabled, with a 2-second maximum fallback delay. Nominal 500ms and 1s are not guaranteed with jitter. Deterministic virtual-time tests turn jitter off; a separate real-clock test checks the random fallback remains within the cap.
- Valid Retry-After delta or HTTP-date takes precedence over fallback. A future date is measured from the injected UTC clock; an elapsed date yields zero. Missing or malformed means fall back. No early retry if the server header exceeds remaining budget: wait for that header unshortened, but the outer timeout interrupts the wait and sends no further request. The fallback cap does not cap a valid header.
- Status/validation errors are controlled; caller cancellation is distinct from attempt timeout or total handler deadline. CLI exit 0 for expected demo success or deliberately simulated user cancellation, 1 failure, 2 usage. Exit 0 for cancellation is a demonstration convention inherited from EP07, not universal.
- `DemoTrace` is a single-operation diagnostic used for synthetic requests and test assertions; never collect live customer input/body as telemetry. Do not automatically add nested or broad default resilience pipelines.

### Modes and outputs

Every recognized run ends with `Attempts: N` (actual mock call count, not number of scheduled retries). Use the exit values to distinguish failure even when CLI command is run successfully.

| Mode, replay option | First output line | Attempts | Exit |
|---|---|---:|---:|
| success, either | DRAFT (offline mock): Use the password reset link on the sign-in page. | 1 | 0 |
| recover503, with | same draft | 3 | 0 |
| recover503, without | Service unavailable; please try again later. | 1 | 1 |
| rate429, with | same draft | 2 | 0 |
| rate429-budget, with | Total handler budget expired; no draft. | 1 | 1 |
| unavailable, with | Service unavailable; please try again later. | 3 | 1 |
| timeout, with | Attempt timeout; no draft. OR Total handler budget expired; no draft. | at most 3 | 1 |
| cancel, with | Request canceled by caller. | 1 | 0 |
| cancel-backoff, with | Request canceled by caller. | 1 | 0 |
| bad400 / bad401 / bad403, with | AI service returned HTTP 400 / 401 / 403. | 1 | 1 |
| invalid-json / empty-text, with | AI service returned an invalid reply. | 1 | 1 |
| rate429-missing / malformed / elapsed, with | same draft | 2 | 0 |
| transport, with | Unable to reach AI service. | 1 | 1 |
| bad500 / bad408, with | AI service returned HTTP 500 / 408. | 1 | 1 |

The jittered timeout run may reach the total deadline before all 3 attempts finish; this is a valid bounded outcome, not a retry guarantee. A scheduled retry may never become a physical request when cancellation or timeout intervenes. `cancel-backoff` requires the replay flag for a retry to be scheduled. Tests explicitly observe a timer registration to prove caller cancellation while waiting; the CLI uses an OnRetry scheduling signal which can fire just before the delay begins. See actual QA/Engineering/ evidence rather than expected values above for exact filmed output.

### Files and tests

- Program.cs: mode, explicit flag, host/DI, demonstration cancellation signals, controlled final result, exit codes and attempt count.
- ResiliencePolicy.cs: pin and compose the named HTTP resilience handler; explicit replay decision, selected predicate, timeout ordering, custom Retry-After precedence, bounded fallback.
- MockAiHandler.cs, DemoScenario.cs: terminal synthetic fixture and sequence.
- DemoTrace.cs: isolated per-operation attempt/retry records, timestamps and synchronization signals.
- IAiService.cs, SupportTicketAssistant.cs, AiClient.cs: EP07 contract and application boundary; HTTP status/JSON validation remains in adapter.
- ControlledClock.cs/ResilienceTests.cs: actual handler integrated into typed HttpClient with fake time and real Polly timers; real-time watchdog only detects a stuck test. Jitter bound verified separately with real clock.
- Assignment / Bonus: complete worked solutions using the included fixture and tests; try them before opening the solutions.

### Verification

`Verify-EP08.sh` or `Verify-EP08.ps1` executes locked restore/build, unit tests and all scripted CLI runs using Python 3. `verify_runs.py` validates exact terminal lines and process exit codes. It records process wall time (includes CLI/host startup, **not** a direct per-attempt or handler timing measurement), actual stdout/stderr and count to JSON. Virtual-time assertions prove exact policy timing independent of noisy process measurements. Historic EP07 files are not bundled or modified; its verified re-run is in the private QA evidence.

### References and boundaries

Microsoft.Extensions.Http.Resilience **10.0.0** is a stable, .NET 10-compatible package. This lesson intentionally uses a custom named `AddResilienceHandler` with only the three strategies above, not the standard handler's additional limiter and circuit breaker. Versions are locked in packages.lock.json. The chosen parameters are educational, not default production settings.

- Microsoft Learn: [Build resilient HTTP apps](https://learn.microsoft.com/en-us/dotnet/core/resilience/http-resilience)
- Microsoft Learn: [HttpClient.Timeout](https://learn.microsoft.com/dotnet/api/system.net.http.httpclient.timeout)
- NuGet: [Microsoft.Extensions.Http.Resilience 10.0.0](https://www.nuget.org/packages/Microsoft.Extensions.Http.Resilience/10.0.0)
- NuGet: [Microsoft.Extensions.TimeProvider.Testing 10.0.0](https://www.nuget.org/packages/Microsoft.Extensions.TimeProvider.Testing/10.0.0)
- RFC 9110 §9.2.2 and §10.2.3: [HTTP Semantics](https://www.rfc-editor.org/rfc/rfc9110.html)
- RFC 6585 §4: [429 Too Many Requests](https://www.rfc-editor.org/rfc/rfc6585.html#section-4)

A real integration requires provider contract validation, independently scoped operation deadline, redacted telemetry, per-provider resilience, authentication, idempotency policy, cost and security controls. Those are not verified by this mock.
