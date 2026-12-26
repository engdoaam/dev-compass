# EP07 Practical assignment — Handle HTTP 400

Extend the existing offline client without changing the public interface or contacting a provider.

1. Add a `badrequest` console scenario to the enum, CLI parsing and mock handler.
2. Let that fixture return HTTP 400. Choose a short controlled error visible to the user (do not expose response body).
3. Verify the terminal does not produce a successful draft on HTTP 400; demonstrate exit code 1.
4. Write one test proving this branch returns a specific controlled message and does not retry.

Expected terminal message in the suggested solution:

```text
Request rejected; check the input.
```

The scenario is synthetic: a real API's 400 can have many causes and must be interpreted using the provider contract. Do not add live keys.

After trying it yourself, read SOLUTION.md.
