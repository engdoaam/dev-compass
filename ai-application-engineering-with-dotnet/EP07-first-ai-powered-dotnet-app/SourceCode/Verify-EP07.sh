#!/usr/bin/env bash
# Verify lesson source (no AI calls and no publishing).
set -euo pipefail
cd -- "$(dirname -- "${BASH_SOURCE[0]}")"
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
mkdir -p Verification
(
  echo "Verification started $(date -u +%FT%TZ)"
  dotnet --info
  dotnet restore DEV_COMPASS_EP07.slnx --disable-parallel -m:1 /nr:false
  dotnet build DEV_COMPASS_EP07.slnx --no-restore --disable-build-servers -m:1
  for mode in success unavailable cancel; do
    echo "=== dotnet run --project DevCompass.EP07 --no-build --no-restore -- $mode ==="
    set +e
    output=$(dotnet run --project DevCompass.EP07 --no-build --no-restore -- "$mode" 2>&1)
    code=$?
    set -e
    printf '%s\nExit code: %s\n' "$output" "$code"
    case "$mode" in
      success) [[ "$code" = 0 && "$output" = "DRAFT (offline mock): Use the password reset link on the sign-in page." ]];;
      unavailable) [[ "$code" = 1 && "$output" = "Service unavailable; please try again later." ]];;
      cancel) [[ "$code" = 0 && "$output" = "Request canceled by caller." ]];;
    esac
  done
  dotnet test DEV_COMPASS_EP07.slnx --no-build --no-restore -m:1 --logger 'trx;LogFileName=EP07-tests.trx' --results-directory "$PWD/Verification"
  sha256sum -c Verification/SOURCE_SHA256.txt
  echo "PASS: build, three exact scenario outputs and exit codes, tests, source hashes."
) 2>&1 | tee Verification/linux-verification.log
