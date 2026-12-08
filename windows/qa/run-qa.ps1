# Automated look-over of the Windows app on a GitHub Windows machine: renders every tray icon
# variant, then opens the flyout, menu and Settings in light and dark mode with sample numbers
# (CLAUDE_USAGE_DEMO) and takes a screenshot of each. Used by .github/workflows/windows-qa.yml.
param(
    [Parameter(Mandatory)] [string]$App,
    [Parameter(Mandatory)] [string]$Out
)

$ErrorActionPreference = "Continue"
New-Item -ItemType Directory -Force $Out | Out-Null
$App = (Resolve-Path $App).Path
$Out = (Resolve-Path $Out).Path
$data = Join-Path $env:LOCALAPPDATA "ClaudeUsageData"
$personalize = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"

Add-Type -AssemblyName System.Windows.Forms, System.Drawing

function Save-Screen([string]$name) {
    $b = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    $bmp = New-Object System.Drawing.Bitmap $b.Width, $b.Height
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen($b.Location, [System.Drawing.Point]::Empty, $b.Size)
    $bmp.Save((Join-Path $Out "$name.png"), [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
}

function Set-Theme([bool]$dark) {
    New-Item -Path $personalize -Force | Out-Null
    $v = if ($dark) { 0 } else { 1 }
    Set-ItemProperty -Path $personalize -Name AppsUseLightTheme -Value $v -Type DWord
    Set-ItemProperty -Path $personalize -Name SystemUsesLightTheme -Value $v -Type DWord
    Set-ItemProperty -Path $personalize -Name EnableTransparency -Value 1 -Type DWord
}

function Run-Scenario([string]$name, [string[]]$arguments, [string]$demo, [bool]$dark, [bool]$fresh = $false) {
    Get-Process ClaudeUsage -ErrorAction SilentlyContinue | Stop-Process -Force
    Start-Sleep -Milliseconds 500
    if ($fresh) { Remove-Item -Recurse -Force (Join-Path $data "settings.json") -ErrorAction SilentlyContinue }
    Set-Theme $dark
    if ($demo) { $env:CLAUDE_USAGE_DEMO = $demo } else { Remove-Item Env:CLAUDE_USAGE_DEMO -ErrorAction SilentlyContinue }
    Start-Process -FilePath $App -ArgumentList $arguments
    Start-Sleep -Seconds 9
    Save-Screen $name
    $alive = [bool](Get-Process ClaudeUsage -ErrorAction SilentlyContinue)
    Add-Content (Join-Path $Out "results.txt") "$name : app running = $alive"
    Get-Process ClaudeUsage -ErrorAction SilentlyContinue | Stop-Process -Force
}

# ---- Machine info ----
$os = Get-CimInstance Win32_OperatingSystem
$screen = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
"OS: $($os.Caption) build $($os.BuildNumber)`nScreen: $($screen.Width) x $($screen.Height)" |
    Set-Content (Join-Path $Out "results.txt")

# ---- Tray icon renders ----
& $App --render-icons (Join-Path $Out "icons")
Start-Sleep -Seconds 3
$count = (Get-ChildItem (Join-Path $Out "icons") -Filter *.png -ErrorAction SilentlyContinue).Count
Add-Content (Join-Path $Out "results.txt") "Icon renders: $count files"

# ---- Windows ----
Run-Scenario "setup-dark" @("--show-flyout") "" $true $true
Run-Scenario "flyout-dark-78" @("--show-flyout") "78,34" $true
Run-Scenario "flyout-light-78" @("--show-flyout") "78,34" $false
Run-Scenario "flyout-dark-40" @("--show-flyout") "40,12" $true
Run-Scenario "flyout-dark-95" @("--show-flyout") "95,91" $true
Run-Scenario "flyout-light-100" @("--show-flyout") "100,62" $false
Run-Scenario "menu-dark" @("--show-menu") "78,34" $true
Run-Scenario "menu-light" @("--show-menu") "78,34" $false
Run-Scenario "settings-dark" @("--show-settings") "78,34" $true
Run-Scenario "settings-light" @("--show-settings") "78,34" $false

# ---- Log ----
$log = Join-Path $data "logs\claude-usage.log"
if (Test-Path $log) { Copy-Item $log (Join-Path $Out "claude-usage.log") }
$errors = if (Test-Path $log) { Select-String -Path $log -Pattern "Unhandled|Fatal|Unobserved" } else { @() }
Add-Content (Join-Path $Out "results.txt") "Errors in log: $(@($errors).Count)"
Get-Content (Join-Path $Out "results.txt")
