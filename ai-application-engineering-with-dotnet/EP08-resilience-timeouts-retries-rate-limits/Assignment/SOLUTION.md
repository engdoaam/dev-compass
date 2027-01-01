# EP08 assignment — full worked cases

The supplied canonical implementation already includes the example solutions. Follow the complete actual methods and tests below, rather than duplicating the source shown in the episode.

- `../DevCompass.EP08/DemoScenario.cs` contains the Rate429 and Bad401 mode parser.
- `../DevCompass.EP08/MockAiHandler.cs` contains the full conditional scripted branch and Retry-After header constructor; its status mapping supplies HTTP 401.
- `../DevCompass.EP08/ResiliencePolicy.cs` contains the complete registration/policy and helper; it allows HTTP 429 only when explicitly replay-safe mock, not 401.
- `../DevCompass.EP08/AiClient.cs` converts final 401 into a controlled AiServiceException, not a draft.
- `../DevCompass.EP08.Tests/ResilienceTests.cs`: full compilable `RetryAfterDeltaTakesPrecedenceOverExponentialDelay` and `StatusOutsideSelectedPolicyDoesNotRetry` (Bad401 test row) show the target behavior. `ControlledClock.cs` is the exact test helper.

From the source root after restore/build:

```sh
dotnet run --project DevCompass.EP08 --no-build -- rate429 --replay-safe-mock
dotnet run --project DevCompass.EP08 --no-build -- bad401 --replay-safe-mock
dotnet test DEV_COMPASS_EP08.slnx --no-build --filter "FullyQualifiedName~RetryAfterDeltaTakesPrecedenceOverExponentialDelay|FullyQualifiedName~StatusOutsideSelectedPolicyDoesNotRetry"
```

The first branch schedules one second, not exponential 0.5 seconds; the virtual clock demonstrates no additional call at 999ms and a second at 1000ms. The 401 branch is not in ShouldHandle, so no retry is scheduled. Both are part of the actual base test suite and CLI verification, not guessed outputs.
