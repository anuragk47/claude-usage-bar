<p align="center"><img src="images/icon.png" width="96" alt="Claude Usage app icon"></p>

<h1 align="center">Claude Usage — Windows guide</h1>

<p align="center"><a href="https://github.com/anuragk47/claude-usage-bar/releases/latest/download/ClaudeUsage-Setup.exe"><img src="images/download-windows.svg" height="56" alt="Download for Windows 11"></a></p>

<p align="center"><a href="guide-macos.md">macOS guide</a> · <b>Windows guide</b> · <a href="../README.md">Back to overview</a></p>

A small gauge sits in the notification area next to your clock and fills up as you use your 5-hour session. Click it for a Windows 11-style panel with your session and weekly limits and when they reset.

---

## Contents

1. [What you need](#1-what-you-need)
2. [Install](#2-install)
3. [Connect your Claude account](#3-connect-your-claude-account)
4. [Keep the icon on your taskbar](#4-keep-the-icon-on-your-taskbar)
5. [Using it](#5-using-it)
6. [Settings](#6-settings)
7. [Updating](#7-updating)
8. [Uninstalling](#8-uninstalling)
9. [Troubleshooting](#9-troubleshooting)
10. [Privacy](#10-privacy)

---

## 1. What you need

- A PC running **Windows 11**. (It's built for Windows 11; Windows 10 version 2004 or later should work too, with a plainer, non-see-through panel.)
- A **paid Claude plan** (Pro, Max or Team) — these are the plans with session and weekly limits
- About **2 minutes**. No administrator password is needed.

---

## 2. Install

### Step 1 — Download

<p align="center"><a href="https://github.com/anuragk47/claude-usage-bar/releases/latest/download/ClaudeUsage-Setup.exe"><b>⬇︎ Download ClaudeUsage-Setup.exe</b></a></p>

That's the one for almost every PC. If your PC has an ARM processor (for example a Surface Pro with Snapdragon or a Copilot+ PC), download **[ClaudeUsage-Setup-arm64.exe](https://github.com/anuragk47/claude-usage-bar/releases/latest/download/ClaudeUsage-Setup-arm64.exe)** instead.

> **Not sure which you have?** Open **Settings → System → About** and look at **System type**. "x64-based processor" → the normal download. "ARM-based processor" → the ARM one. (The normal one also runs on ARM PCs, just a little slower.)

### Step 2 — Run it

Open **ClaudeUsage-Setup.exe** from your Downloads folder. Windows may stop it with a blue box:

> **Windows protected your PC** — Microsoft Defender SmartScreen prevented an unrecognized app from starting.

This is expected. Click **More info**, then **Run anyway**.

> **Why the warning?** Windows warns about apps that aren't signed with a paid code-signing certificate. This free app is open source instead: you can read every line of code in this repo, and the installer is built from it automatically by GitHub.

The installer takes a few seconds. It installs for your Windows account only, adds **Claude Usage** to the Start menu, and opens the app.

---

## 3. Connect your Claude account

The first time it opens, the Claude Usage panel appears in the bottom-right corner and asks you to connect. Pick **one** option — Claude Code, claude.ai and the Claude apps all share the same limits, so any of them shows the same numbers.

### Option A — Sign in with claude.ai *(recommended)*

1. Click **Sign in with claude.ai**. A window opens with claude.ai's normal sign-in page.
2. Sign in **with your email address** (Claude emails you a code or link).
3. The window closes by itself when you're in, and the panel opens with your usage.

> **"Continue with Google" may not work** in this window — Google sometimes blocks sign-ins from windows inside apps. Use your email instead, or Option C.

### Option B — Use Claude Code's sign-in *(if you use Claude Code every day)*

Click **Use Claude Code's sign-in**. If you're signed in to Claude Code on this PC, your usage appears within a few seconds. Nothing else to do: the app reads the sign-in Claude Code saved (in `%USERPROFILE%\.claude`).

> **Only if you use Claude Code regularly.** Claude Code's sign-in lasts a few hours and renews itself only while you use Claude Code. If you go a while without it, the panel fades your last numbers and offers **Renew in Terminal** (starts Claude Code for you; type `/exit` once it has loaded) or **Switch to claude.ai sign-in**.

### Option C — Paste a session key *(advanced)*

Use this if Option A doesn't work for you (for example, you sign in to Claude with Google). You'll copy a value from claude.ai in your normal browser.

**In Edge or Chrome:**
1. Go to [claude.ai](https://claude.ai) and make sure you're signed in.
2. Press **F12** (or **Ctrl + Shift + I**) to open Developer Tools.
3. Click the **Application** tab → **Cookies** → **https://claude.ai**. (If you can't see **Application**, click **»** to find it.)
4. Find **sessionKey** in the list, double-click its **Value** and press **Ctrl + C** to copy it.

**In Firefox:** press **F12**, click **Storage** → **Cookies** → **https://claude.ai**, find **sessionKey** and copy its value.

Then click **Paste a session key instead…** in the panel, paste with **Ctrl + V**, and click **Connect**.

> Treat this key like a password — anyone who has it can use your Claude account. It's stored only on your PC. It expires after a while; if the app says you're signed out, paste a fresh one.

---

## 4. Keep the icon on your taskbar

Windows 11 hides new tray icons under the **^** arrow next to the clock, so at first the gauge is in there. To keep it always visible:

1. Right-click an empty part of the taskbar → **Taskbar settings**. (Or click **Open taskbar settings** in the tip at the top of the panel.)
2. Expand **Other system tray icons**.
3. Turn on **Claude Usage**.

Or simply click **^** and drag the gauge onto the taskbar next to the clock.

---

## 5. Using it

### The tray icon

| You see | It means |
|---|---|
| The **gauge** filling up | How full your current 5-hour session is. It fills from left to right as you use Claude. |
| White (or black on a light taskbar) | Plenty left |
| 🟠 **Amber** | 75% or more used — the limit is getting close |
| 🔴 **Red** | 90% or more used — almost out |
| **Faded** | The numbers may be out of date: the sign-in expired, or the app couldn't check for over 15 minutes |
| An **empty gauge with a dot** | Not connected yet — click it to connect |

**Hover** over the icon for the exact numbers, for example *Claude · Session 78% (resets in 1 hr 48 min) · Week 34%*.

Prefer a number? Right-click → **Tray icon** and pick one of three styles:

| Style | What it shows |
|---|---|
| **Gauge** *(default)* | The filling gauge. Easiest to read. |
| **Gauge with number** | A smaller gauge with your session % underneath |
| **Number** | Just your session % (shows **!** at the limit) |

The numbers are small at 100% display scaling; they're clearer at 125% and above (Settings → System → Display → Scale).

### The panel

Click the gauge to open the panel. Click anywhere else, press **Esc** or click the gauge again to close it.

- **Current session** — how much of your 5-hour session you've used, a bar, and when it resets ("Resets in 1 hr 48 min")
- **This week** — your weekly limit across all models, with the day and time it resets ("Resets Thu, 9:30 AM"). If your plan has separate Opus or Sonnet limits, they're listed underneath.
- A badge appears from 75%: **Getting close**, then **Almost at limit** at 90% and **Limit reached** at 100%. At the limit, the reset line tells you when you can use Claude again.
- The bottom strip shows when the numbers were last updated (hover it to see which account is connected), with **Refresh** and **Settings** buttons.
- **···** at the top opens the same menu as right-clicking the icon.

The panel is see-through (Windows' frosted-glass Acrylic) and follows your light or dark mode and accent colour. If you've turned off transparency effects or battery saver is on, it's solid instead — that's Windows' normal behaviour.

### The right-click menu

- **Refresh now** — check again right away
- **Open usage on claude.ai** — opens claude.ai's usage page in your browser
- **Tray icon** — Gauge, Gauge with number or Number
- **Start with Windows** — a tick means it's on
- **Settings…**
- **Restart to update** — appears when a new version has downloaded
- **Quit Claude Usage**

### How often it checks

You never need to refresh by hand. It checks every **2 minutes**, every **minute** from 75% and every **30 seconds** from 90%, and right after your session resets so the gauge empties straight away. When you're away from your PC for 10 minutes it slows to every 10 minutes, and it stops completely while the PC is locked, asleep or offline — then checks again as soon as you're back.

---

## 6. Settings

Right-click the icon → **Settings…** (or the ⚙ button in the panel).

| Setting | What it does |
|---|---|
| **Account** | Shows how you're connected. Switch between claude.ai and Claude Code sign-in, or **Sign out**. |
| **Tray icon** | Gauge, Gauge with number or Number |
| **Show weekly usage in the tooltip** | Adds your weekly % to the hover text. *(On by default)* |
| **Notify me near the limit** | Off, **At 90%** *(default)*, or **At 75% and 90%**. A Windows notification for your session and weekly limits, once per limit. |
| **Start with Windows** | Starts the app when you sign in to Windows. *(Turned on after you first connect; you can turn it off.)* |
| **Check for updates automatically** | Downloads new versions in the background. *(On by default)* |

---

## 7. Updating

Updates arrive by themselves: the app checks this repo's releases once a day and downloads new versions in the background. When one is ready, right-click the icon → **Restart to update to …**. If you don't, it's installed the next time you quit the app.

To check right now: **Settings → Check for updates**. Your settings and sign-in are kept.

---

## 8. Uninstalling

1. Right-click the icon → **Quit Claude Usage**.
2. Open **Settings → Apps → Installed apps**, find **Claude Usage**, click **···** → **Uninstall**.
3. *(Optional)* Delete its saved settings and claude.ai sign-in: press **Win + R**, type `%LOCALAPPDATA%\ClaudeUsageData`, press **Enter**, and delete that folder.

---

## 9. Troubleshooting

<details>
<summary><b>Windows says "Windows protected your PC"</b></summary>

Click **More info**, then **Run anyway**. See [Install](#step-2--run-it) for why.
</details>

<details>
<summary><b>I can't see the icon</b></summary>

It's probably under the **^** arrow next to the clock. See [Keep the icon on your taskbar](#4-keep-the-icon-on-your-taskbar). If it isn't there either, open **Claude Usage** from the Start menu — opening it again brings up the panel.
</details>

<details>
<summary><b>"Continue with Google" doesn't work in the sign-in window</b></summary>

Google sometimes refuses sign-ins inside apps. Sign in with your email address instead, or use [Option C](#option-c--paste-a-session-key-advanced).
</details>

<details>
<summary><b>It says Claude Code's sign-in has expired</b></summary>

Claude Code's sign-in only renews while you use Claude Code. Click **Renew in Terminal** in the panel (type `/exit` once Claude Code has loaded), or **Switch to claude.ai sign-in**, which doesn't lapse.
</details>

<details>
<summary><b>The panel says loading is taking longer than usual</b></summary>

Check your internet connection or VPN. If it still doesn't load, click **Choose another way to connect** and try a different option.
</details>

<details>
<summary><b>The numbers look faded or say they may be out of date</b></summary>

The app keeps showing your last numbers and quietly retries; it only warns once they're more than 15 minutes old (Anthropic sometimes limits how often usage can be checked). Click **Try again** or **Refresh**. If it doesn't clear, **Settings → Sign out** and connect again.
</details>

<details>
<summary><b>It says Microsoft Edge WebView2 is missing</b></summary>

Windows 11 includes it, but it can be removed. Install the **Evergreen Bootstrapper** from [Microsoft's WebView2 page](https://developer.microsoft.com/microsoft-edge/webview2/), or use Option B.
</details>

<details>
<summary><b>Something else isn't working</b></summary>

Right-click the icon → **Settings…** → **Open log folder**, and attach `claude-usage.log` to a [GitHub issue](https://github.com/anuragk47/claude-usage-bar/issues). It contains your usage percentages and errors, but never your sign-in.
</details>

---

## 10. Privacy

- Everything runs **on your PC**. There's no server, account or tracking.
- To read your usage, the app talks only to Anthropic: `claude.ai` (Options A and C) or `api.anthropic.com` (Option B) — the same numbers as claude.ai → Settings → Usage.
- To check for updates, it also asks GitHub for this repo's latest release once a day (turn this off in Settings).
- Your claude.ai sign-in is kept by the app on this PC only, in `%LOCALAPPDATA%\ClaudeUsageData`. Claude Code's sign-in stays where Claude Code keeps it; the app only reads it.
