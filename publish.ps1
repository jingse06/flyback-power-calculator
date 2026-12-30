$ErrorActionPreference = "Stop"
$localDotnet = Join-Path $env:USERPROFILE ".dotnet8\dotnet.exe"
$dotnet = if (Test-Path $localDotnet) { $localDotnet } else { "dotnet" }
& $dotnet publish (Join-Path $PSScriptRoot "FlybackWinUI3.csproj") `
    -c Release -r win-x64 --self-contained true -p:Platform=x64 `
    -p:PublishSingleFile=false -p:WindowsAppSDKSelfContained=true `
    -o (Join-Path $PSScriptRoot "publish")
