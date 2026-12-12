# Builds Claude Usage for Windows and packs the installers.
#
#   pwsh windows/build.ps1 -Version 1.1.0
#
# Output in windows/dist:
#   ClaudeUsage-Setup.exe          installer (Intel/AMD and ARM PCs)
#   ClaudeUsage-win-Portable.zip   no-install copy
#   releases.*.json, *.nupkg …     the update feed the app checks on GitHub Releases
param(
    [string]$Version = "0.0.1"
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
Set-Location $root

Write-Host "== Core checks"
dotnet run --project tests/ClaudeUsage.Core.Checks -c Release
if ($LASTEXITCODE -ne 0) { throw "Core checks failed" }

Write-Host "== Installing vpk (Velopack packer)"
dotnet tool update -g vpk
if ($LASTEXITCODE -ne 0) { throw "Couldn't install vpk" }

Remove-Item -Recurse -Force publish, releases, dist -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force dist | Out-Null

Write-Host "== Building (runs on the .NET Framework 4.8 built into Windows)"
dotnet publish src/ClaudeUsage/ClaudeUsage.csproj -c Release -p:Version=$Version -o publish/win
if ($LASTEXITCODE -ne 0) { throw "Publish failed" }

Write-Host "== Packing"
vpk pack --packId ClaudeUsage --packVersion $Version --packDir publish/win --mainExe ClaudeUsage.exe `
    --packTitle "Claude Usage" --packAuthors "anuragk47" --icon src/ClaudeUsage/Assets/app.ico `
    --runtime win-x64 --channel win --outputDir releases
if ($LASTEXITCODE -ne 0) { throw "vpk pack failed" }

Write-Host "== Collecting files"
Get-ChildItem releases | Format-Table Name, Length
# Stable names for the download links; everything else is the update feed, kept as vpk named it.
Copy-Item releases/ClaudeUsage-win-Setup.exe dist/ClaudeUsage-Setup.exe
Get-ChildItem releases | Where-Object { $_.Name -notlike "*-Setup.exe" } | Copy-Item -Destination dist
Get-ChildItem dist | Format-Table Name, Length
$app = (Get-ChildItem publish/win -Recurse | Measure-Object Length -Sum).Sum
Write-Host ("== Size: app folder {0:N1} MB, installer {1:N1} MB" -f ($app / 1MB), ((Get-Item dist/ClaudeUsage-Setup.exe).Length / 1MB))
