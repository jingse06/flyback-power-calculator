$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$localDotnet = Join-Path $env:USERPROFILE ".dotnet8\dotnet.exe"
$dotnet = if (Test-Path $localDotnet) { $localDotnet } else { "dotnet" }

$stage = Join-Path $env:TEMP "FlybackPowerCalculatorStage"
if (Test-Path $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }

$appOut = Join-Path $stage "app"
& $dotnet publish (Join-Path $root "FlybackWinUI3.csproj") `
    -c Release -r win-x64 --self-contained true -p:Platform=x64 `
    -p:PublishSingleFile=false -p:WindowsAppSDKSelfContained=true `
    -o $appOut -v minimal
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$payload = Join-Path $root "SelfExtractLauncher\payload.zip"
if (Test-Path $payload) { Remove-Item -LiteralPath $payload -Force }
Compress-Archive -Path (Join-Path $appOut "*") -DestinationPath $payload -CompressionLevel Optimal

$launcherOut = Join-Path $stage "launcher"
& $dotnet publish (Join-Path $root "SelfExtractLauncher\SelfExtractLauncher.csproj") `
    -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true -o $launcherOut -v minimal
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$dist = Join-Path $root "dist"
New-Item -ItemType Directory -Path $dist -Force | Out-Null
$launcherExe = Get-ChildItem -LiteralPath $launcherOut -Filter "*.exe" | Select-Object -First 1
Copy-Item -LiteralPath $launcherExe.FullName `
    -Destination (Join-Path $dist "FlybackPowerCalculator-v1.0.0-win-x64-onefile.exe") -Force
Write-Output (Join-Path $dist "FlybackPowerCalculator-v1.0.0-win-x64-onefile.exe")
