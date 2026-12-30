$ErrorActionPreference = "Stop"
$localDotnet = Join-Path $env:USERPROFILE ".dotnet8\dotnet.exe"
$dotnet = if (Test-Path $localDotnet) { $localDotnet } else { "dotnet" }
& $dotnet build (Join-Path $PSScriptRoot "FlybackWinUI3.csproj") -c Release -p:Platform=x64
