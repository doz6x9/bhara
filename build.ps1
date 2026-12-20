# Builds the solution and runs the tests.
# Uses the .NET 10 SDK at E:\dotnet (plain "dotnet" on this PC points to an old runtime without an SDK).
param([switch]$NoTest)

$ErrorActionPreference = 'Stop'
$dotnet = if ($env:BHARA_DOTNET) { $env:BHARA_DOTNET } else { 'E:\dotnet\dotnet.exe' }
if (-not $env:NUGET_PACKAGES) { $env:NUGET_PACKAGES = 'E:\nuget\packages' }
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'

Set-Location $PSScriptRoot
& $dotnet build Bhara.slnx -c Release
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

if (-not $NoTest) {
    & $dotnet test tests\Bhara.Tests -c Release --no-build
    exit $LASTEXITCODE
}
