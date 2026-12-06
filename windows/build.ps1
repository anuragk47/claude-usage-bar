# Builds Claude Usage for Windows and packs the installers.
#
#   pwsh windows/build.ps1 -Version 1.1.0
#
# Output in windows/dist:
#   ClaudeUsage-Setup.exe          installer for Intel/AMD PCs (x64)
#   ClaudeUsage-Setup-arm64.exe    installer for ARM PCs
#   ClaudeUsage-win-Portable.zip   no-install copy (x64)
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

foreach ($rid in @("win-x64", "win-arm64")) {
    Write-Host "== Publishing $rid"
    dotnet publish src/ClaudeUsage/ClaudeUsage.csproj -c Release -r $rid --self-contained true `
        -p:Version=$Version -p:DebugType=none -o "publish/$rid"
    if ($LASTEXITCODE -ne 0) { throw "Publish failed for $rid" }

    $channel = if ($rid -eq "win-x64") { "win" } else { "win-arm64" }
    Write-Host "== Packing $rid (channel $channel)"
    vpk pack --packId ClaudeUsage --packVersion $Version --packDir "publish/$rid" --mainExe ClaudeUsage.exe `
        --packTitle "Claude Usage" --packAuthors "anuragk47" --icon src/ClaudeUsage/Assets/app.ico `
        --runtime $rid --channel $channel --outputDir releases
    if ($LASTEXITCODE -ne 0) { throw "vpk pack failed for $rid" }
}

Write-Host "== Collecting files"
Get-ChildItem releases | Format-Table Name, Length
# Stable names for the download links; everything else is the update feed, kept as vpk named it.
Copy-Item releases/ClaudeUsage-win-Setup.exe dist/ClaudeUsage-Setup.exe
Copy-Item releases/ClaudeUsage-win-arm64-Setup.exe dist/ClaudeUsage-Setup-arm64.exe
Get-ChildItem releases | Where-Object { $_.Name -notlike "*-Setup.exe" } | Copy-Item -Destination dist
Get-ChildItem dist | Format-Table Name, Length
