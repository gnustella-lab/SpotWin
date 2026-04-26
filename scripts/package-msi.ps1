$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$project = Join-Path $repoRoot "src\SpotWin\SpotWin.csproj"
$installer = Join-Path $repoRoot "installer\SpotWin.Installer\SpotWin.Installer.wixproj"
$publishDir = Join-Path $repoRoot "src\SpotWin\bin\Release\net8.0-windows10.0.19041.0\win-x64\publish"

dotnet publish $project -c Release -p:PublishProfile=win-x64-self-contained
dotnet build $installer -c Release "-p:PublishDir=$publishDir"
