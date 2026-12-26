# Suggested assignment solution

The complete patch `solution.patch` is intentionally separate from the base lesson source.

Copy the repository to a disposable folder, then from the copied SourceCode directory:

```bash
git apply --check Assignment/solution.patch
git apply Assignment/solution.patch
dotnet build DEV_COMPASS_EP07.slnx
dotnet run --project DevCompass.EP07 --no-build -- badrequest
dotnet test DEV_COMPASS_EP07.slnx --no-build
```

Expected output: `Request rejected; check the input.` and exit 1.

The enum and CLI branch select the new scenario. The mock supplies a deterministic 400. The HTTP adapter maps the status into a controlled failure without reading/logging the raw response; the existing Program catch controls exit 1. The test checks the message and verifies a single transport call. The application layer and provider-neutral interface are unchanged.
