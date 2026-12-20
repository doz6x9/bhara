# Makes one self-contained bhara.exe in dist\ভাড়ার-হিসাব\ (nothing to install on the landlord's PC).
# Existing data in that folder (Excel file, backup\, কাগজপত্র\) is left alone.

$ErrorActionPreference = 'Stop'
$dotnet = if ($env:BHARA_DOTNET) { $env:BHARA_DOTNET } else { 'E:\dotnet\dotnet.exe' }
if (-not $env:NUGET_PACKAGES) { $env:NUGET_PACKAGES = 'E:\nuget\packages' }
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'

Set-Location $PSScriptRoot
$out = Join-Path $PSScriptRoot 'dist\ভাড়ার-হিসাব'

& $dotnet publish src\Bhara -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:DebugType=None `
    -o $out
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$exe = Get-Item (Join-Path $out 'bhara.exe')
"Published: $($exe.FullName) ({0:N0} MB)" -f ($exe.Length / 1MB)
