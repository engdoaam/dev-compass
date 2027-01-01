# EP08 — Bonus Challenge

Prove with deterministic tests that a valid Retry-After HTTP-date beyond the 8-second total handler budget cannot trigger an early retry. Then cancel a selected mock retry during its 500ms fallback waiting period and prove the operation ended as caller cancellation, not timeout/503.

Requirements:
- At most one actual attempt in each case.
- Observe the scheduled timer before advancing or canceling, not an arbitrary real sleep.
- No successful reply after cancellation or budget expiration.
- Distinguish scheduled retry from actual second send.
- No live requests.
