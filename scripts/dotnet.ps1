# Finds a .NET 10 SDK and sets $dotnet. Dot-sourced by build.ps1 and publish.ps1.
# Order: the BHARA_DOTNET environment variable, then "dotnet" on the PATH.

$dotnet = if ($env:BHARA_DOTNET) { $env:BHARA_DOTNET } else { (Get-Command dotnet -ErrorAction SilentlyContinue).Source }
if (-not $dotnet) { throw 'dotnet was not found. Install the .NET 10 SDK, or set BHARA_DOTNET to the full path of dotnet.exe.' }

$sdks = & $dotnet --list-sdks 2>$null
if (-not ($sdks -match '^10\.')) {
    throw "No .NET 10 SDK found for '$dotnet'. Install the .NET 10 SDK, or set BHARA_DOTNET to a .NET 10 dotnet.exe."
}

$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
