# EP08 — Assignment

On a disposable copy, hide/remove the already implemented `Rate429` and `Bad401` fixture branches and their tests. Implement them yourself without changing the provider-neutral interface, introducing live URLs, or adding general retry behavior.

1. A first-call HTTP 429 returns a valid Retry-After delta of one second and then a 200 draft in explicit replay-safe mock mode.
2. HTTP 401 stays terminal, shows no draft, makes a single call even in replay-safe mock mode and returns exit 1.
3. Use the same typed client policy. Write deterministic tests with fake time: no second call at 999ms, retry at 1000ms, exactly two calls for 429; exactly one call for 401 and controlled error.
4. Explain why real 401 is not solved by repeatedly sending the same unauthorized request, and why a live POST does not inherit the mock opt-in.

Expected: `rate429 --replay-safe-mock` gives draft and Attempts: 2, exit 0; `bad401 --replay-safe-mock` gives HTTP 401 error and Attempts: 1, exit 1.
