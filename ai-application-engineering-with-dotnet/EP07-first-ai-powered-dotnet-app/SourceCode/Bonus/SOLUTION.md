# Suggested bonus solution

The baseline test `CallerCancellationReachesWaitingMock` demonstrates the start-signal and cancellation flow. The stronger optional test in `solution.patch` makes handler-side cancellation and call count explicit. It does not alter the app shown in the video.

In a copy of the baseline directory:

```bash
git apply --check Bonus/solution.patch
git apply Bonus/solution.patch
dotnet test DEV_COMPASS_EP07.slnx
```

Before canceling, we await a start signal and assert the completion task is unfinished. Inside the fake transport, we await an infinite delay with the token handed to the actual handler; catching OperationCanceledException and confirming its token is canceled signal that the lower-level fake observed cancellation. A bounded wait only protects the runner from hanging. We assert cancellation and a single call; a returned reply or AiServiceException would fail the test. This is not timing based and adds no retry logic.
