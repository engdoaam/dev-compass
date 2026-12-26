# Verify a trusted local copy of EP07's source; no publication or AI calls.
$ErrorActionPreference = 'Stop'
# PowerShell 7 may otherwise throw on the intentional exit code 1.
$PSNativeCommandUseErrorActionPreference = $false
Push-Location $PSScriptRoot
try {
    $env:DOTNET_NOLOGO = '1'
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    $outputDir = Join-Path $PSScriptRoot 'Verification'
    New-Item -ItemType Directory -Force $outputDir | Out-Null
    Start-Transcript -Path (Join-Path $outputDir "windows-verification.log") -Force
    try {
        dotnet --info
        if ($LASTEXITCODE -ne 0) { throw "dotnet --info failed" }
        dotnet restore DEV_COMPASS_EP07.slnx --disable-parallel -m:1 /nr:false
        if ($LASTEXITCODE -ne 0) { throw "restore failed" }
        dotnet build DEV_COMPASS_EP07.slnx --no-restore --disable-build-servers -m:1
        if ($LASTEXITCODE -ne 0) { throw "build failed" }

        $cases = @(
            @{ Name='success'; Expected='DRAFT (offline mock): Use the password reset link on the sign-in page.'; Code=0 },
            @{ Name='unavailable'; Expected='Service unavailable; please try again later.'; Code=1 },
            @{ Name='cancel'; Expected='Request canceled by caller.'; Code=0 }
        )
        foreach ($case in $cases) {
            $mode = $case.Name
            Write-Host "=== dotnet run --project DevCompass.EP07 --no-build --no-restore -- $mode ==="
            $actual = @(& dotnet run --project DevCompass.EP07 --no-build --no-restore -- $mode)
            $code = $LASTEXITCODE
            $actual | ForEach-Object { Write-Host $_ }
            Write-Host "Exit code: $code"
            if (($actual -join "`n") -cne $case.Expected -or $code -ne $case.Code) {
                throw "Unexpected output or exit code for $mode"
            }
        }
        dotnet test DEV_COMPASS_EP07.slnx --no-build --no-restore -m:1 --logger 'trx;LogFileName=EP07-windows-tests.trx' --results-directory $outputDir
        if ($LASTEXITCODE -ne 0) { throw "tests failed" }
        Get-Content (Join-Path $outputDir 'SOURCE_SHA256.txt') | ForEach-Object {
            if ($_ -notmatch '^([A-Fa-f0-9]{64})  (.+)$') { throw "Invalid manifest row: $_" }
            $expectedHash = $Matches[1]
            $relativePath = $Matches[2]
            $actualHash = (Get-FileHash -Algorithm SHA256 -Path (Join-Path $PSScriptRoot $relativePath)).Hash
            if ($actualHash -ne $expectedHash) { throw "Source hash mismatch: $relativePath" }
            Write-Host "SHA256 OK $relativePath"
        }
        Write-Host "PASS: build, three exact scenario outputs and exit codes, tests, source hashes."
    }
    finally {
        Stop-Transcript
    }
}
finally {
    Pop-Location
}
