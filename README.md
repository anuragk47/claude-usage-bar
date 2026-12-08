<p align="center"><img src="docs/images/icon.png" width="128" alt="Claude Usage app icon"></p>

<h1 align="center">Claude Usage Bar</h1>

<p align="center"><b>See how much of your Claude limit you've used — right next to your clock, on Mac and Windows.</b></p>

<p align="center">
  <a href="https://github.com/anuragk47/claude-usage-bar/releases/latest/download/ClaudeUsage.dmg"><img src="docs/images/download-macos.svg" height="64" alt="Download for macOS"></a>
  &nbsp;
  <a href="https://github.com/anuragk47/claude-usage-bar/releases/latest/download/ClaudeUsage-Setup.exe"><img src="docs/images/download-windows.svg" height="64" alt="Download for Windows 11"></a>
</p>

<p align="center"><sub>Free · open source · macOS 13+ (Apple Silicon and Intel) · Windows 11 (<a href="https://github.com/anuragk47/claude-usage-bar/releases/latest/download/ClaudeUsage-Setup-arm64.exe">ARM PCs</a>) · <a href="https://github.com/anuragk47/claude-usage-bar/releases/latest">all downloads</a></sub></p>

No more opening Claude → Settings → Usage every time. A small gauge sits next to your clock — in the Mac menu bar or the Windows taskbar — and fills up as you use your 5-hour session. Click it to see your session and weekly limits, and when they reset.

<p align="center"><img src="docs/images/menu-bar.png" width="520" alt="Claude Usage Bar in the macOS menu bar, showing 58% · 75%"></p>

<p align="center">
  <img src="docs/images/menu.png" height="420" alt="Click the gauge: current session and weekly limits with reset times">
  &nbsp;&nbsp;
  <img src="docs/images/options.png" height="420" alt="Options: show weekly % in the menu bar, alerts, open at login">
</p>
<p align="center"><sub>On Mac: click the gauge for your session and weekly limits, with exactly when they reset · Options right in the menu</sub></p>

- 🟢 **Always visible** — your current session (and, if you like, your weekly limit) next to the clock
- 🟠 **Warns you early** — turns amber at 75% and red at 90%
- 🔔 **Notifications** before you hit the limit, so you're never cut off mid-task
- 🪟 **Feels native on both** — a standard macOS menu like Battery or Wi-Fi; on Windows 11, a frosted-glass panel like the volume and Wi-Fi panels. Light and dark mode on both.
- 🔒 **Private** — runs entirely on your computer and talks only to Anthropic

> **Not an official Anthropic app.** It reads the same numbers you see on claude.ai → Settings → Usage, using endpoints Anthropic doesn't document. If Anthropic changes them, the app may stop working until it's updated.

---

## Setup guide

Pick your computer — each guide covers installing, connecting your Claude account, using it, updating and troubleshooting.

<p align="center">
  <a href="docs/guide-macos.md"><img src="docs/images/guide-macos.svg" height="44" alt="macOS guide"></a>
  &nbsp;
  <a href="docs/guide-windows.md"><img src="docs/images/guide-windows.svg" height="44" alt="Windows guide"></a>
</p>

<details>
<summary><b>Quick start on Mac</b></summary>

1. [Download ClaudeUsage.dmg](https://github.com/anuragk47/claude-usage-bar/releases/latest/download/ClaudeUsage.dmg), open it and drag **Claude Usage** to **Applications**.
2. Open it. When macOS says it can't verify the app, go to **System Settings → Privacy & Security** and click **Open Anyway** (once).
3. Click **Sign In to claude.ai…** in the menu that drops down and sign in with your email.

[Full macOS guide →](docs/guide-macos.md)
</details>

<details>
<summary><b>Quick start on Windows 11</b></summary>

1. [Download ClaudeUsage-Setup.exe](https://github.com/anuragk47/claude-usage-bar/releases/latest/download/ClaudeUsage-Setup.exe) and run it. If Windows says it protected your PC, click **More info → Run anyway** (once).
2. Click **Sign in with claude.ai** in the panel that opens and sign in with your email.
3. To keep the gauge next to the clock: **Settings → Personalization → Taskbar → Other system tray icons** → turn on **Claude Usage**.

[Full Windows guide →](docs/guide-windows.md)
</details>

---

## For developers

**Mac:** a native AppKit + SwiftUI menu bar app (`NSStatusItem` with an `NSMenu`), no dependencies and no Xcode project — `swiftc` compiles `Sources/*.swift` and the bundle is ad-hoc signed.

| File | What's in it |
|---|---|
| `Sources/App.swift` | App entry, status item, menu, options |
| `Sources/UsageMenuView.swift` | The usage section at the top of the menu (SwiftUI) |
| `Sources/UsageStore.swift` | Fetching usage (Claude Code keychain token or claude.ai session), parsing, back-off, notifications, sign-in window |
| `build.sh` | Builds and installs to `/Applications` |
| `scripts/make-dmg.sh` | Builds a universal (Apple Silicon + Intel) app and `dist/ClaudeUsage.dmg` |
| `scripts/dmg-settings.py` | Layout of the .dmg window for [dmgbuild](https://dmgbuild.readthedocs.io): size, icon positions, background |
| `.github/workflows/release.yml` | On a `v*` tag, builds the .dmg on GitHub's Macs and the Windows installers on GitHub's Windows machines, and attaches them to a Release |
| `docs/guide-macos.md`, `docs/guide-windows.md` | The user guides |
| `Resources/` | App icon: `AppIcon.icns` (used by the app), `AppIcon.png` (1024 px master) and `AppIcon-source.html` (its editable source); `dmg-background.png` / `@2x` (the .dmg window, source in `dmg-background.html`) |

**Windows:** the app lives in [`windows/`](windows): a WPF tray app on .NET 10 (`windows/src/ClaudeUsage`), with the usage parsing, thresholds and polling schedule in a plain library (`windows/src/ClaudeUsage.Core`) checked by `dotnet run --project windows/tests/ClaudeUsage.Core.Checks`. `windows/build.ps1` builds both installers with [Velopack](https://velopack.io); `.github/workflows/release.yml` runs it on GitHub's Windows machines for each release.

To publish a new version: on GitHub, **Releases → Draft a new release**, create a tag like `v1.0.1` and **Publish release** (or `git tag v1.0.1 && git push origin v1.0.1`). GitHub builds the .dmg and the Windows installers and attaches them to the release within a few minutes.

Issues and pull requests are welcome.

## License

[MIT](LICENSE) © Anurag Kumar
