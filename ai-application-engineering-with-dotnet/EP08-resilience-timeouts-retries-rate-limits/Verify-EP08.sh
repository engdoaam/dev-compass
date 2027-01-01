#!/usr/bin/env bash
set -euo pipefail
cd -- "$(dirname -- "${BASH_SOURCE[0]}")"
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
qa="${1:-Verification}"
mkdir -p "$qa"
qa="$(cd "$qa" && pwd)"
(
  dotnet --info
  dotnet restore DEV_COMPASS_EP08.slnx --locked-mode --disable-parallel -m:1 /nr:false
  dotnet build DEV_COMPASS_EP08.slnx --no-restore --disable-build-servers -m:1
  dotnet test DEV_COMPASS_EP08.slnx --no-build --no-restore -m:1 --logger 'trx;LogFileName=EP08-tests.trx' --results-directory "$qa"
  python3 verify_runs.py "$qa"
  sha256sum -c SOURCE_SHA256.txt
) 2>&1 | tee "$qa/verify.log"
