param([string]$EvidenceDir = 'Verification')
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
Push-Location $PSScriptRoot
try {
    $env:DOTNET_NOLOGO = '1'
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    New-Item -ItemType Directory -Path $EvidenceDir -Force | Out-Null
    $qa = (Resolve-Path $EvidenceDir).Path
    Start-Transcript -Path (Join-Path $qa 'windows-verify.log') -Force
    try {
        dotnet --info
        if ($LASTEXITCODE -ne 0) { throw 'dotnet --info failed' }
        dotnet restore DEV_COMPASS_EP08.slnx --locked-mode --disable-parallel -m:1 /nr:false
        if ($LASTEXITCODE -ne 0) { throw 'restore failed' }
        dotnet build DEV_COMPASS_EP08.slnx --no-restore --disable-build-servers -m:1
        if ($LASTEXITCODE -ne 0) { throw 'build failed' }
        dotnet test DEV_COMPASS_EP08.slnx --no-build --no-restore -m:1 --logger 'trx;LogFileName=EP08-tests.trx' --results-directory $qa
        if ($LASTEXITCODE -ne 0) { throw 'tests failed' }
        python verify_runs.py $qa
        if ($LASTEXITCODE -ne 0) { throw 'CLI verification failed' }
        Get-Content SOURCE_SHA256.txt | ForEach-Object {
            if ($_ -notmatch '^([a-fA-F0-9]{64})  (.+)$') { throw 'Invalid hash manifest' }
            $expected = $Matches[1]; $file = $Matches[2]
            if ((Get-FileHash -Algorithm SHA256 $file).Hash -ne $expected) { throw "Hash mismatch: $file" }
            Write-Host "SHA256 OK $file"
        }
        Write-Host 'PASS: build, unit tests, CLI scenarios and source hashes.'
    }
    finally { Stop-Transcript }
}
finally { Pop-Location }
