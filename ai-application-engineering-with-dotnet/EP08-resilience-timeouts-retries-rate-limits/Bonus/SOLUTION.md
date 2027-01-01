# EP08 bonus — full worked cases

The canonical source includes the complete solution. See:
- `../DevCompass.EP08/MockAiHandler.cs`: Rate429Budget uses a valid clock-relative HTTP-date 30 seconds ahead; CancelBackoff returns 503 on the first call and would recover only if a subsequent request really occurs.
- `../DevCompass.EP08/ResiliencePolicy.cs`: custom delay generator honors a valid header without shortening; the outer 8-second timeout interrupts the wait. Polly receives the caller token.
- `../DevCompass.EP08.Tests/ControlledClock.cs`: timer synchronization and clock advancement.
- `../DevCompass.EP08.Tests/ResilienceTests.cs`: complete runnable methods `FutureHttpDateIsNotShortenedToFitRemainingBudget` and `CallerCancellationDuringBackoffNeverMakesSecondCall`.

From the source root after restore/build:

```sh
dotnet run --project DevCompass.EP08 --no-build -- rate429-budget --replay-safe-mock
dotnet run --project DevCompass.EP08 --no-build -- cancel-backoff --replay-safe-mock
dotnet test DEV_COMPASS_EP08.slnx --no-build --filter "FullyQualifiedName~FutureHttpDateIsNotShortenedToFitRemainingBudget|FullyQualifiedName~CallerCancellationDuringBackoffNeverMakesSecondCall"
```

The first test observes the full 30-second delay registration, advances to 7.999 seconds and confirms only one call; at 8 seconds it observes TimeoutRejectedException and the total-budget marker. It proves the 2-second fallback cap did not clip the server delay. The second test sees the 500ms timer registered, cancels its token and checks cancellation, one attempt, no total-budget marker even after advancing clock by 20 seconds. The CLI uses a retry-scheduled signal; the test is stricter because it verifies cancellation once the timer is actually registered.
