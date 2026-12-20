# Builds the solution and runs the tests.
# Needs the .NET 10 SDK. If the "dotnet" on your PATH is older, set BHARA_DOTNET to a .NET 10 dotnet.exe.
param([switch]$NoTest)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'scripts\dotnet.ps1')

Set-Location $PSScriptRoot
& $dotnet build Bhara.slnx -c Release
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

if (-not $NoTest) {
    & $dotnet test tests\Bhara.Tests -c Release --no-build
    exit $LASTEXITCODE
}
