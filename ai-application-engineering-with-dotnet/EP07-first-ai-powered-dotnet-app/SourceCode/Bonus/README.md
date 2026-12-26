# EP07 Bonus — Prove cancellation reaches the waiting handler

Write a deterministic test where the synthetic handler waits asynchronously until the caller cancels. Synchronize on a "started" signal rather than sleep timings.

Acceptance:
- The test waits for the handler to start.
- The caller requests cancellation.
- The handler observes cancellation and exits.
- The operation throws cancellation (not a 503 error), produces no draft, and makes exactly one request.
- A watchdog timeout can fail a hung test, but must not simulate cancellation itself.
- No real endpoint or key.

See `SOLUTION.md` after attempting the challenge.
