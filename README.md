<p align="center"><img src="docs/images/icon.png" width="128" alt="Claude Usage app icon"></p>

<h1 align="center">Claude Usage Bar</h1>

<p align="center"><b>See how much of your Claude limit you've used — right next to your clock, on Mac and Windows.</b></p>

<p align="center">
  <a href="https://github.com/anuragk47/claude-usage-bar/releases/latest/download/ClaudeUsage.dmg"><img src="docs/images/download-macos.svg" height="64" alt="Download for macOS"></a>
  &nbsp;
  <a href="https://github.com/anuragk47/claude-usage-bar/releases/latest/download/ClaudeUsage-Setup.exe"><img src="docs/images/download-windows.svg" height="64" alt="Download for Windows 11"></a>
</p>

<p align="center"><sub>Free · open source · macOS 13+ (Apple Silicon and Intel) · Windows 11 (Intel, AMD and ARM PCs) · <a href="https://github.com/anuragk47/claude-usage-bar/releases/latest">all downloads</a></sub></p>

<p align="center"><a href="https://github.com/anuragk47/claude-usage-bar/releases"><img src="https://raw.githubusercontent.com/anuragk47/claude-usage-bar/badges/downloads.svg" height="40" alt="Downloads"></a></p>

No more opening Claude → Settings → Usage every time. A small gauge sits next to your clock — in the Mac menu bar or the Windows taskbar — and fills up as you use your 5-hour session. Click it to see your session and weekly limits, and when they reset.

<p align="center"><img src="docs/images/menu-bar.png" width="520" alt="Claude Usage Bar in the macOS menu bar, showing 58% · 75%"></p>

<p align="center">
  <img src="docs/images/menu.png" height="420" alt="Click the gauge: current session and weekly limits with reset times">
  &nbsp;&nbsp;
  <img src="docs/images/options.png" height="420" alt="Options: show weekly % in the menu bar, alerts, open at login">
</p>
<p align="center"><sub>On Mac: click the gauge for your session and weekly limits, with exactly when they reset · Options right in the menu</sub></p>

<p align="center">
  <img src="docs/images/win-panel-dark.png" height="400" alt="Windows 11: the frosted-glass panel in dark mode, above the gauge in the taskbar">
  &nbsp;&nbsp;
  <img src="docs/images/win-panel-light.png" height="400" alt="Windows 11: the same panel in light mode">
</p>
<p align="center"><sub>On Windows 11: a frosted-glass panel like Wi-Fi and volume, in dark or light mode</sub></p>

- 🟢 **Always visible** — your current session (and, if you like, your weekly limit) next to the clock
- 🟠 **Warns you early** — turns amber at 75% and red at 90%
- 🔔 **Notifications** before you hit the limit, so you're never cut off mid-task
- 🪟 **Feels native on both** — a standard macOS menu like Battery or Wi-Fi; on Windows 11, a frosted-glass panel like the volume and Wi-Fi panels. Light and dark mode on both.
- 🔒 **Private** — runs entirely on your computer and talks only to Anthropic (plus a daily update check with GitHub)
- ✨ **Keeps itself up to date** — new versions install in a click on Mac and in the background on Windows

> **Not an official Anthropic app.** It reads the same numbers you see on claude.ai → Settings → Usage, using endpoints Anthropic doesn't document. If Anthropic changes them, the app may stop working until it's updated.

---

## Contents

Pick your computer and jump to any step.

| | 🍎 macOS | 🪟 Windows 11 |
|---|---|---|
| **What you need** | [Mac requirements](#mac-need) | [PC requirements](#win-need) |
| **Install** | [Download and open the .dmg](#mac-install) | [Download and run the installer](#win-install) |
| **Connect your Claude account** | [Sign in](#mac-connect) | [Sign in](#win-connect) |
| **Keep it visible** | Always in the menu bar | [Pin the icon to the taskbar](#win-taskbar) |
| **Using it** | [Menu bar and menu](#mac-using) | [Tray icon, panel and menu](#win-using) |
| **Options** | [Options](#mac-options) | [Settings](#win-settings) |
| **Updating** | [Updating](#mac-updating) | [Updating](#win-updating) |
| **Uninstalling** | [Uninstalling](#mac-uninstalling) | [Uninstalling](#win-uninstalling) |
| **Troubleshooting** | [Troubleshooting](#mac-troubleshooting) | [Troubleshooting](#win-troubleshooting) |
| **Privacy** | [Privacy](#mac-privacy) | [Privacy](#win-privacy) |

[For developers](#for-developers) · [License](#license)

---

<a name="macos-guide"></a>

## 🍎 macOS guide

<a name="mac-need"></a>

### 1. What you need

- A Mac running **macOS 13 Ventura or later** (Apple menu  → About This Mac shows your version). Works on Apple Silicon and Intel Macs.
- A **paid Claude plan** (Pro, Max or Team) — these are the plans with session and weekly limits
- About **2 minutes**

---

<a name="mac-install"></a>

### 2. Install

#### Step 1 — Download

<p align="center"><a href="https://github.com/anuragk47/claude-usage-bar/releases/latest/download/ClaudeUsage.dmg"><b>⬇︎ Download ClaudeUsage.dmg</b></a></p>

Or go to the [Releases page](https://github.com/anuragk47/claude-usage-bar/releases/latest) and click **ClaudeUsage.dmg** under *Assets*. It works on both Apple Silicon (M1 and later) and Intel Macs.

#### Step 2 — Drag it to Applications

Open **ClaudeUsage.dmg** from your Downloads folder. A window like this appears: drag **Claude Usage** onto the **Applications** folder.

<p align="center"><img src="docs/images/dmg.png" width="560" alt="Drag Claude Usage onto the Applications folder"></p>

Then close the window and eject the disk image (the ⏏ next to "Claude Usage" in Finder's sidebar).

#### Step 3 — Open it the first time

Open **Applications** and double-click **Claude Usage**. macOS will stop it with this message, because the app isn't from the App Store or a registered Apple developer:

<p align="center"><img src="docs/images/notopened.png" width="330" alt="“Claude Usage” Not Opened — click Done"></p>

This is expected. Click **Done** (not Move to Trash), then:

1. Open **System Settings** (Apple menu  → System Settings) and click **Privacy & Security** in the sidebar.
2. Scroll down to **Security**. You'll see **"Claude Usage" was blocked to protect your Mac.** Click **Open Anyway**.

   <p align="center"><img src="docs/images/openanyway.png" width="600" alt="Privacy & Security — click Open Anyway"></p>

3. Confirm with **Open Anyway** again and your Mac password or Touch ID.

You only do this once. A gauge appears in your menu bar and the menu opens so you can connect your account.

> **Why the warning?** Apple charges developers $99 a year to sign and notarize apps. This free app is open source instead: you can read every line of code in this repo, and the download is built from it automatically by GitHub.

#### Prefer Terminal? Build it from the source instead

Skip this if you used the .dmg above. Building it yourself avoids the security warning, but needs Apple's free command-line tools and a couple of Terminal commands.

1. Click the green **Code** button at the top of this page → **Download ZIP**, then double-click the ZIP in Downloads to unzip it.
2. Open **Terminal**: press **⌘ Command + Space**, type **Terminal**, press **Return**.
3. Install Apple's command-line tools (one time only). Paste this and press **Return**, then click **Install** in the window that pops up. If it says **"already installed"**, carry on.

   ```bash
   xcode-select --install
   ```

4. Type `cd` and a **space**, drag the unzipped **claude-usage-bar-main** folder into the Terminal window, and press **Return**.
5. Build and install:

   ```bash
   ./build.sh
   ```

   After about 30 seconds you'll see **"Installed to /Applications/Claude Usage.app"** and the gauge appears in your menu bar.

   <p align="center"><img src="docs/images/terminal.png" width="620" alt="Terminal after a successful build"></p>

Comfortable with git? It's one line:

```bash
git clone https://github.com/anuragk47/claude-usage-bar.git && cd claude-usage-bar && ./build.sh
```

---

<a name="mac-connect"></a>

### 3. Connect your Claude account

The first time it opens, the menu drops down by itself and asks you to connect. Pick **one** option — Claude Code, claude.ai and the Claude apps all share the same limits, so any of them shows the same numbers.

<p align="center"><img src="docs/images/setup.png" width="415" alt="The connect menu on first launch: Sign In to claude.ai (recommended), Use Claude Code on This Mac, Paste Session Key"></p>

#### Option A — Sign In to claude.ai *(recommended)*

1. Click **Sign In to claude.ai…**. A small window opens with claude.ai's normal sign-in page.
2. Sign in **with your email address** (Claude emails you a code or link).
3. The window closes by itself when you're in, and your usage appears.

> **"Continue with Google" may not work** in this window — Google blocks sign-ins from small embedded windows. Use your email instead, or Option C.

#### Option B — Use Claude Code on This Mac *(if you use Claude Code every day)*

1. Click **Use Claude Code on This Mac**.
2. macOS asks whether **Claude Usage** may use the "Claude Code-credentials" item in your keychain. Type your Mac password and click **Always Allow**.

   <img src="docs/images/keychain.png" width="420" alt="macOS keychain prompt — click Always Allow">

That's it — your usage appears within a few seconds. Clicking **Always Allow** (not just Allow) stops the question from coming back every minute.

> **Only if you use Claude Code regularly.** Claude Code's sign-in lasts a few hours and renews itself only while you use Claude Code. If you go a while without it, the menu fades your last numbers and offers **Renew in Terminal…** (starts Claude Code for you; type `/exit` once it has loaded) or **Switch to claude.ai Sign-In…**.

#### Option C — Paste Session Key *(advanced)*

Use this if Option A doesn't work for you (for example, you sign in to Claude with Google). You'll copy a value from claude.ai in your normal browser.

**In Chrome, Arc or Edge:**
1. Go to [claude.ai](https://claude.ai) and make sure you're signed in.
2. Press **⌥ Option + ⌘ Command + I** to open Developer Tools.
3. Click the **Application** tab → **Cookies** → **https://claude.ai**.
4. Find **sessionKey** in the list and double-click its **Value**, then press **⌘ Command + C** to copy it.

**In Safari:**
1. Safari menu → **Settings** → **Advanced** → tick **Show features for web developers**.
2. Go to [claude.ai](https://claude.ai), signed in, and press **⌥ Option + ⌘ Command + I**.
3. Click the **Storage** tab → **Cookies** → **claude.ai**, find **sessionKey** and copy its value.

Then click **Paste Session Key…** in the menu, paste with **⌘ Command + V**, and click **Connect**.

> Treat this key like a password — anyone who has it can use your Claude account. It's stored only on your Mac. It expires after a while; if the app says you're signed out, paste a fresh one.

---

<a name="mac-using"></a>

### 4. Using it

#### The menu bar

<p align="center"><img src="docs/images/menu-bar.png" width="520" alt="The gauge in the menu bar: session 58%, weekly 75% in amber"></p>

| You see | It means |
|---|---|
| The **gauge** | How full your current 5-hour session is. The needle moves right as you use Claude. |
| **58%** | Current session used |
| **58% · 75%** | Session used · weekly limit used (the weekly part can be turned off in [Options](#mac-options)). In the picture above, the weekly limit is amber because it's past 75%. |
| Normal colour | Plenty left |
| 🟠 **Amber** | 75% or more used — the limit is getting close |
| 🔴 **Red** | 90% or more used — almost out |

Hover over the gauge for a quick summary.

#### The menu

Click the gauge to open the menu.

<p align="center"><img src="docs/images/menu.png" width="330" alt="The menu, showing current session and weekly limits"></p>

- **Current Session** — how much of your 5-hour session you've used, and exactly when it resets ("Resets in 2h 11m · 4:30 PM")
- **Weekly Limits** — your weekly limit across all models, plus separate Opus or Sonnet limits if your plan has them
- The small line at the bottom shows which account is connected and when the numbers were last updated
- **Refresh** (⌘R) — check again right now. The app also refreshes by itself every minute.
- **Open Claude** — opens the Claude desktop app (or claude.ai if you don't have it)
- **Usage Settings** — opens claude.ai's usage page
- **Plans & Billing** — opens claude.ai's billing page, if you want to upgrade
- **Update to …** — appears at the top when a new version is ready (see [Updating](#mac-updating))
- **Check for Updates…** — check for a new version right now
- **Quit Claude Usage** (⌘Q)

---

<a name="mac-options"></a>

### 5. Options

Click the gauge → **Options**. A tick means it's on.

<p align="center"><img src="docs/images/options.png" width="537" alt="The Options submenu"></p>

| Option | What it does |
|---|---|
| **Show Weekly % in Menu Bar** | Shows your weekly limit next to the session one (`42% · 18%`). Turn it off to show only the session. *(On by default)* |
| **Alert at 80% and 95%** | Sends a Mac notification when your session or weekly limit reaches 80% and again at 95%. *(On by default)* |
| **Open at Login** | Starts the app automatically when you log in to your Mac. *(Off by default — turn this on so it's always there)* |
| **Check for Updates Automatically** | Checks this repo's releases once a day for a new version. *(On by default)* |
| **Disconnect Account** | Signs out, so you can connect a different account or pick another option. |

> **Notifications not showing?** The first time, macOS asks whether Claude Usage may send notifications — click **Allow**. You can change this later in System Settings → Notifications → Claude Usage.

---

<a name="mac-updating"></a>

### 6. Updating

From version 1.1.0, the app updates itself. Once a day it checks this repo for a new version; when there is one, the menu shows **Update to …** at the top. Click it, then **Install Update**: the app downloads it, checks it's genuine, replaces itself and reopens. No dragging, and no **Open Anyway** again.

To check right now: click the gauge → **Check for Updates…**. Your settings and sign-in are kept.

**On 1.0.3 or earlier?** Those versions can't update themselves, so update by hand once:

1. Click the gauge → **Quit Claude Usage**.
2. Download the latest **[ClaudeUsage.dmg](https://github.com/anuragk47/claude-usage-bar/releases/latest/download/ClaudeUsage.dmg)** and drag Claude Usage to Applications again. Choose **Replace** when asked.
3. Open it. You may need to click **Open Anyway** once more (step 3 of [Install](#mac-install)).

If you built it yourself, run `./build.sh` from the new source instead (builds from source don't check for updates on their own).

> If you connected with Claude Code (Option B), macOS may ask about keychain access again after an update — click **Always Allow** once more.

---

<a name="mac-uninstalling"></a>

### 7. Uninstalling

1. Click the gauge → **Quit Claude Usage**.
2. Open **Finder → Applications** and drag **Claude Usage** to the Trash.
3. *(Optional)* Remove its saved settings and any downloaded update by pasting this into Terminal:
   ```bash
   defaults delete com.anurag.claudeusagebar
   rm -rf ~/Library/Caches/com.anurag.claudeusagebar
   ```
4. *(Optional)* If you turned on Open at Login, check **System Settings → General → Login Items** and remove any leftover entry.

---

<a name="mac-troubleshooting"></a>

### 8. Troubleshooting

<details>
<summary><b>I can't see the gauge in my menu bar</b></summary>

On MacBooks with a notch, macOS hides menu bar icons that don't fit. Quit a few other menu bar apps, or hold **⌘ Command** and drag icons to make room. Also check the app is running: open **Applications → Claude Usage**.
</details>

<details>
<summary><b>I don't see "Open Anyway" in Privacy & Security</b></summary>

It only appears for about an hour after you tried to open the app. Double-click **Claude Usage** in Applications again, click **Done**, then go straight back to **System Settings → Privacy & Security** and scroll down.
</details>

<details>
<summary><b>macOS says the app "is damaged and can't be opened"</b></summary>

This sometimes happens with downloaded apps that aren't notarized. Open Terminal and paste this, then press Return and open the app again:

```bash
xattr -dr com.apple.quarantine "/Applications/Claude Usage.app"
```
</details>

<details>
<summary><b>Terminal says "swiftc not found" or "xcrun: error"</b> (building from source)</summary>

Apple's developer tools aren't installed. Run `xcode-select --install`, click **Install**, wait for it to finish, then run `./build.sh` again.
</details>

<details>
<summary><b>Terminal says "permission denied: ./build.sh"</b> (building from source)</summary>

Run this once, then try again:

```bash
chmod +x build.sh
```
</details>

<details>
<summary><b>It's stuck on "Loading usage…"</b></summary>

- **Connected with Claude Code?** macOS is probably waiting for you to allow keychain access, and the prompt can open behind other windows. Look for it (Mission Control helps: swipe up with three fingers) and click **Always Allow**.
- **Connected with claude.ai?** claude.ai may be slow or blocked on your network (VPNs and office networks can do this). The app gives up after about 30–45 seconds and tells you.
- Either way, the menu offers **Choose Another Way to Connect…** while nothing has loaded, so you can switch to a different sign-in option.
</details>

<details>
<summary><b>The menu says "Claude Code's sign-in has expired"</b></summary>

Claude Code renews its sign-in only while you use it. Click the gauge and choose **Renew in Terminal…**: Terminal opens and starts Claude Code; once it has loaded, type `/exit`. Your numbers come back within a minute. If you rarely use Claude Code, choose **Switch to claude.ai Sign-In…** instead, so it doesn't happen again.
</details>

<details>
<summary><b>The menu says "Claude Code isn't signed in on this Mac"</b></summary>

Either sign in to Claude Code first (run `claude` in Terminal and follow the steps), or choose **Sign In to claude.ai…** (recommended) or **Paste Session Key…** instead.
</details>

<details>
<summary><b>macOS keeps asking for keychain access</b></summary>

Click **Always Allow** rather than **Allow**. It asks once more after each update, because every build counts as a slightly different app to macOS.
</details>

<details>
<summary><b>An amber message says the usage request failed</b></summary>

Anthropic sometimes limits how often usage can be checked. The app keeps showing your last numbers and quietly retries; the message only appears if your numbers are more than 15 minutes out of date. If it doesn't clear, choose **Refresh**, or **Options → Disconnect Account** and connect again.
</details>

<details>
<summary><b>It says I'm signed out of claude.ai</b></summary>

claude.ai sessions last for weeks but do eventually end. Connect again with **Sign In to claude.ai…** or paste a fresh session key.
</details>

---

<a name="mac-privacy"></a>

### 9. Privacy

- Everything runs **on your Mac**. There's no server, account or tracking.
- To read your usage, the app talks only to Anthropic: `claude.ai` (Options A and C) or `api.anthropic.com` (Option B) — the same numbers as claude.ai → Settings → Usage.
- To check for updates, it also asks GitHub for this repo's latest release once a day (turn this off in Options). Updates are signed, and the app refuses one that isn't.
- Your sign-in stays where it already lives: Claude Code's sign-in stays in your macOS keychain, and claude.ai sign-ins are kept by the app on this Mac only.

<p align="right"><a href="#contents">↑ Back to contents</a></p>

---

<a name="windows-guide"></a>

## 🪟 Windows 11 guide

A small gauge sits in the notification area next to your clock and fills up as you use your 5-hour session. Click it for a Windows 11-style panel with your session and weekly limits and when they reset.

<a name="win-need"></a>

### 1. What you need

- A PC running **Windows 11**. Windows 10 isn't supported.
- A **paid Claude plan** (Pro, Max or Team) — these are the plans with session and weekly limits
- About **2 minutes**. No administrator password is needed.

---

<a name="win-install"></a>

### 2. Install

#### Step 1 — Download

<p align="center"><a href="https://github.com/anuragk47/claude-usage-bar/releases/latest/download/ClaudeUsage-Setup.exe"><b>⬇︎ Download ClaudeUsage-Setup.exe</b></a></p>

It's one small download (about 12 MB, and about 3 MB once installed) for every Windows 11 PC, including ARM PCs such as Copilot+ PCs. It uses the .NET Framework that's built into Windows, so there's nothing else to install.

<a name="win-run"></a>

#### Step 2 — Run it

Open **ClaudeUsage-Setup.exe** from your Downloads folder. Windows may stop it with a blue box:

> **Windows protected your PC** — Microsoft Defender SmartScreen prevented an unrecognized app from starting.

This is expected. Click **More info**, then **Run anyway**.

<p align="center">
  <img src="docs/images/win-smartscreen.png" width="340" alt="Windows protected your PC — click More info">
  &nbsp;
  <img src="docs/images/win-smartscreen-runanyway.png" width="340" alt="After More info — click Run anyway">
</p>

> **Why the warning?** Windows warns about apps that aren't signed with a paid code-signing certificate. This free app is open source instead: you can read every line of code in this repo, and the installer is built from it automatically by GitHub.

The installer takes a few seconds. It installs for your Windows account only, adds **Claude Usage** to the Start menu, and opens the app.

---

<a name="win-connect"></a>

### 3. Connect your Claude account

The first time it opens, the Claude Usage panel appears in the bottom-right corner and asks you to connect. Pick **one** option — Claude Code, claude.ai and the Claude apps all share the same limits, so any of them shows the same numbers.

<p align="center"><img src="docs/images/win-connect.png" width="380" alt="The connect panel: Sign in with claude.ai (recommended), Use Claude Code's sign-in, or Paste a session key"></p>

#### Option A — Sign in with claude.ai *(recommended)*

1. Click **Sign in with claude.ai**. A window opens with claude.ai's normal sign-in page.
2. Sign in **with your email address** (Claude emails you a code or link).
3. The window closes by itself when you're in, and the panel opens with your usage.

<p align="center"><img src="docs/images/win-signin.png" width="320" alt="The Sign in to Claude window, showing claude.ai's sign-in page"></p>

> **"Continue with Google" may not work** in this window — Google sometimes blocks sign-ins from windows inside apps. Use your email instead, or Option C.

#### Option B — Use Claude Code's sign-in *(if you use Claude Code every day)*

Click **Use Claude Code's sign-in**. If you're signed in to Claude Code on this PC, your usage appears within a few seconds. Nothing else to do: the app reads the sign-in Claude Code saved (in `%USERPROFILE%\.claude`).

> **Only if you use Claude Code regularly.** Claude Code's sign-in lasts a few hours and renews itself only while you use Claude Code. If you go a while without it, the panel fades your last numbers and offers **Renew in Terminal** (starts Claude Code for you; type `/exit` once it has loaded) or **Switch to claude.ai sign-in**.

<a name="win-option-c"></a>

#### Option C — Paste a session key *(advanced)*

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

<a name="win-taskbar"></a>

### 4. Keep the icon on your taskbar

Windows 11 hides new tray icons under the **^** arrow next to the clock, so at first the gauge is in there. To keep it always visible:

1. Right-click an empty part of the taskbar → **Taskbar settings**. (Or click **Open taskbar settings** in the tip at the top of the panel.)
2. Expand **Other system tray icons**.
3. Turn on **Claude Usage**.

Or simply click **^** and drag the gauge onto the taskbar next to the clock.

---

<a name="win-using"></a>

### 5. Using it

#### The tray icon

| You see | It means |
|---|---|
| The **gauge** filling up | How full your current 5-hour session is. It fills from left to right as you use Claude. |
| White (or black on a light taskbar) | Plenty left |
| 🟠 **Amber** | 75% or more used — the limit is getting close |
| 🔴 **Red** | 90% or more used — almost out |
| **Faded** | The numbers may be out of date: the sign-in expired, or the app couldn't check for over 15 minutes |
| An **empty gauge with a dot** | Not connected yet — click it to connect |

**Hover** over the icon for the exact numbers:

<p align="center"><img src="docs/images/win-tooltip.png" width="507" alt="Tooltip: Claude · Session 24% (resets in 4 hr 36 min) · Week 16%"></p>

Prefer a number? Right-click → **Tray icon** and pick one of three styles:

| Style | Looks like | What it shows |
|---|---|---|
| **Gauge** *(default)* | <img src="docs/images/win-icon-gauge.png" width="150" alt="Gauge icon in the taskbar"> | The filling gauge. Easiest to read. |
| **Gauge with number** | <img src="docs/images/win-icon-gauge-number.png" width="150" alt="Gauge with 24 underneath"> | A smaller gauge with your session % underneath |
| **Number** | <img src="docs/images/win-icon-number.png" width="150" alt="The number 24 in the taskbar"> | Just your session % (shows **!** at the limit) |

The numbers are small at 100% display scaling; they're clearer at 125% and above (Settings → System → Display → Scale).

#### The panel

Click the gauge to open the panel. Click anywhere else, press **Esc** or click the gauge again to close it.

<p align="center"><img src="docs/images/win-panel-dark.png" width="380" alt="The panel: current session 24%, resets in 4 hr 37 min; this week 16%, resets Thu 05:30"></p>

- **Current session** — how much of your 5-hour session you've used, a bar, and when it resets ("Resets in 1 hr 48 min")
- **This week** — your weekly limit across all models, with the day and time it resets ("Resets Thu, 9:30 AM"). If your plan has separate Opus or Sonnet limits, they're listed underneath.
- A badge appears from 75%: **Getting close**, then **Almost at limit** at 90% and **Limit reached** at 100%. At the limit, the reset line tells you when you can use Claude again.
- The bottom strip shows when the numbers were last updated (hover it to see which account is connected), with **Refresh** and **Settings** buttons.
- **···** at the top opens the same menu as right-clicking the icon.

The panel is see-through (Windows' frosted-glass Acrylic) and follows your light or dark mode and accent colour. If you've turned off transparency effects or battery saver is on, it's solid instead — that's Windows' normal behaviour.

#### The right-click menu

<p align="center"><img src="docs/images/win-menu.png" width="400" alt="Right-click menu: Refresh now, Open usage on claude.ai, Tray icon styles, Start with Windows, Settings, Quit"></p>

- **Refresh now** — check again right away
- **Open usage on claude.ai** — opens claude.ai's usage page in your browser
- **Tray icon** — Gauge, Gauge with number or Number
- **Start with Windows** — a tick means it's on
- **Settings…**
- **Restart to update** — appears when a new version has downloaded
- **Quit Claude Usage**

#### How often it checks

You never need to refresh by hand. It checks every **2 minutes**, every **minute** from 75% and every **30 seconds** from 90%, and right after your session resets so the gauge empties straight away. When you're away from your PC for 10 minutes it slows to every 10 minutes, and it stops completely while the PC is locked, asleep or offline — then checks again as soon as you're back.

---

<a name="win-settings"></a>

### 6. Settings

Right-click the icon → **Settings…** (or the ⚙ button in the panel).

<p align="center"><img src="docs/images/win-settings.png" width="400" alt="The Settings window: tray icon style, tooltip, notifications, Start with Windows, updates"></p>

| Setting | What it does |
|---|---|
| **Account** | Shows how you're connected. Switch between claude.ai and Claude Code sign-in, or **Sign out**. |
| **Tray icon** | Gauge, Gauge with number or Number |
| **Show weekly usage in the tooltip** | Adds your weekly % to the hover text. *(On by default)* |
| **Notify me near the limit** | Off, **At 90%** *(default)*, or **At 75% and 90%**. A Windows notification for your session and weekly limits, once per limit. |
| **Start with Windows** | Starts the app when you sign in to Windows. *(Off by default — turn this on so it's always there)* |
| **Check for updates automatically** | Downloads new versions in the background. *(On by default)* |

---

<a name="win-updating"></a>

### 7. Updating

Updates arrive by themselves: the app checks this repo's releases once a day and downloads new versions in the background. When one is ready, right-click the icon → **Restart to update to …**. If you don't, it's installed the next time you quit the app.

To check right now: **Settings → Check for updates**. Your settings and sign-in are kept.

---

<a name="win-uninstalling"></a>

### 8. Uninstalling

1. Right-click the icon → **Quit Claude Usage**.
2. Open **Settings → Apps → Installed apps**, find **Claude Usage**, click **···** → **Uninstall**.
3. *(Optional)* Delete its saved settings and claude.ai sign-in: press **Win + R**, type `%LOCALAPPDATA%\ClaudeUsageData`, press **Enter**, and delete that folder.

---

<a name="win-troubleshooting"></a>

### 9. Troubleshooting

<details>
<summary><b>Windows says "Windows protected your PC"</b></summary>

Click **More info**, then **Run anyway**. See [Install](#win-run) for why.
</details>

<details>
<summary><b>I can't see the icon</b></summary>

It's probably under the **^** arrow next to the clock. See [Keep the icon on your taskbar](#win-taskbar). If it isn't there either, open **Claude Usage** from the Start menu — opening it again brings up the panel.
</details>

<details>
<summary><b>"Continue with Google" doesn't work in the sign-in window</b></summary>

Google sometimes refuses sign-ins inside apps. Sign in with your email address instead, or use [Option C](#win-option-c).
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

<a name="win-privacy"></a>

### 10. Privacy

- Everything runs **on your PC**. There's no server, account or tracking.
- To read your usage, the app talks only to Anthropic: `claude.ai` (Options A and C) or `api.anthropic.com` (Option B) — the same numbers as claude.ai → Settings → Usage.
- To check for updates, it also asks GitHub for this repo's latest release once a day (turn this off in Settings).
- Your claude.ai sign-in is kept by the app on this PC only, in `%LOCALAPPDATA%\ClaudeUsageData`. Claude Code's sign-in stays where Claude Code keeps it; the app only reads it.

<p align="right"><a href="#contents">↑ Back to contents</a></p>

---

## For developers

**Mac:** a native AppKit + SwiftUI menu bar app (`NSStatusItem` with an `NSMenu`) and no Xcode project — `swiftc` compiles `Sources/*.swift` and the bundle is ad-hoc signed. The one dependency is [Sparkle](https://sparkle-project.org) for updates, downloaded at a pinned version and checksum by `scripts/fetch-sparkle.sh`.

| File | What's in it |
|---|---|
| `Sources/App.swift` | App entry, status item, menu, options |
| `Sources/UsageMenuView.swift` | The usage section at the top of the menu (SwiftUI) |
| `Sources/Updater.swift` | Updates via Sparkle: daily checks, the menu's **Update to …** item, Check for Updates… |
| `Sources/UsageStore.swift` | Fetching usage (Claude Code keychain token or claude.ai session), parsing, back-off, notifications, sign-in window |
| `build.sh` | Builds and installs to `/Applications` |
| `scripts/make-dmg.sh` | Builds a universal (Apple Silicon + Intel) app and `dist/ClaudeUsage.dmg` |
| `scripts/fetch-sparkle.sh` | Downloads Sparkle once into `.build/` and checks its SHA-256 |
| `scripts/make-appcast.sh` | Signs the .dmg and writes `dist/appcast.xml`, the update feed attached to each release (checks the signature with `scripts/check-update-signature.py` first) |
| `scripts/dmg-settings.py` | Layout of the .dmg window for [dmgbuild](https://dmgbuild.readthedocs.io): size, icon positions, background |
| `.github/workflows/release.yml` | On a `v*` tag, builds the .dmg on GitHub's Macs and the Windows installers on GitHub's Windows machines, and attaches them to a Release |
| `.github/workflows/download-stats.yml` | Every 6 hours, counts installer downloads (.dmg and Setup .exe) and writes the README badge to the `badges` branch |
| `scripts/make-badge.py` | Draws that badge (`downloads.svg`): the app icon with a swinging needle and blinking eyes, the count and a sparkle |
| `Resources/` | App icon: `AppIcon.icns` (used by the app), `AppIcon.png` (1024 px master) and `AppIcon-source.html` (its editable source); `dmg-background.png` / `@2x` (the .dmg window, source in `dmg-background.html`) |

**Windows:** the app lives in [`windows/`](windows): a WPF tray app on the .NET Framework 4.8 built into Windows, so the download stays a few MB (`windows/src/ClaudeUsage`), with the usage parsing, thresholds and polling schedule in a plain library (`windows/src/ClaudeUsage.Core`) checked by `dotnet run --project windows/tests/ClaudeUsage.Core.Checks`. `windows/build.ps1` builds the installer with [Velopack](https://velopack.io); `.github/workflows/release.yml` runs it on GitHub's Windows machines for each release.

To publish a new version: on GitHub, **Releases → Draft a new release**, create a tag like `v1.2.0` and **Publish release** (or `git tag v1.2.0 && git push origin v1.2.0`). GitHub builds the .dmg, its update feed (`appcast.xml`) and the Windows installer and attaches them to the release within a few minutes. Installed copies on both platforms pick the new version up by themselves. The Mac step needs the `SPARKLE_PRIVATE_KEY` secret (see Mac updates below).

**Mac updates:** installed copies read `appcast.xml` from the latest release (`SUFeedURL` in `Info.plist`) and only install an update whose EdDSA signature matches `SUPublicEDKey`. The release workflow signs with the `SPARKLE_PRIVATE_KEY` secret and stops if it's missing or doesn't match the public key. To set up a fork: download [Sparkle](https://github.com/sparkle-project/Sparkle/releases), run `./bin/generate_keys` (prints the public key for `Info.plist`), then `./bin/generate_keys -x sparkle-key.txt` and paste that file's contents into a repository secret named `SPARKLE_PRIVATE_KEY`; delete the file afterwards. The key stays in your login keychain; losing it means installed copies can't update anymore.

Issues and pull requests are welcome.

## License

[MIT](LICENSE) © Anurag Kumar
