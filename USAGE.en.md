# Antigravity Boot Launcher (AgyBoot) Usage & Customization Guide

[简体中文](USAGE.md) | **English**

> **Overview**: A lightweight, zero-intrusive startup animation and Windows DWM live window handoff launcher for **Google Antigravity**.  
> For three-column character artwork and acrylic glass UI theming, pair it with the standalone [**`agy-themer`**](https://github.com/kitsuneurin/agy-themer) plugin.

---

## Table of Contents
1. [Quick Start](#1-quick-start)
2. [DWM Window Handoff Pipeline](#2-dwm-window-handoff-pipeline)
3. [Custom Startup Video & Keyframes](#3-custom-startup-video--keyframes)
4. [One-Click Shortcut Integration & Restore](#4-one-click-shortcut-integration--restore)
5. [Command-Line Arguments (CLI)](#5-command-line-arguments-cli)
6. [Full Configuration Reference (boot.json)](#6-full-configuration-reference-bootjson)
7. [FAQ](#7-faq)

---

## 1. Quick Start

### 1.1 Build & Direct Launch
1. Ensure [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) is installed (or use `AgyBoot.exe` directly from a release build);
2. Build in the project root:
   ```powershell
   dotnet build AgyBoot.csproj -c Release
   ```
3. Double-click **`Launch-AgyBoot.cmd`** (or run `bin/Release/net8.0-windows/AgyBoot.exe`):
   * The window automatically centers (or aligns with the previously recorded Antigravity window position and size);
   * Plays [`media/startup.mp4`](media/startup.mp4) using `UniformToFill` aspect-preserving scaling by default;
   * Silently launches Antigravity in the background and smoothly fades in and transfers focus via a DWM thumbnail once the window stabilizes.

### 1.2 Playback Shortcuts & Interaction
* **`Esc` / `Space` / `Enter`**: Skip the rest of the animation and switch straight into Antigravity;
* **`M` key / Top-left mute button**: Mute or unmute audio at any time;
* **Left-click drag** (in `Centered` mode): Reposition the launcher window.

---

## 2. DWM Window Handoff Pipeline

```text
[Launch AgyBoot]
       │
       ├─▶ ① Foreground: Creates a borderless topmost window from cached bounds or boot.json and plays the video
       │
       ├─▶ ② Background: Checks if an Antigravity window is already running (hot-start check)
       │      • Not running: Auto-detects path and launches with --remote-debugging-port=0
       │      • Already running: Executes Full / FastHandoff / InstantFocus per HotStartAction
       │
       ├─▶ ③ Readiness probe: Checks main window handle and SendMessageTimeout responsiveness every 200ms
       │      • Ready once stable for >= 0.4s continuously
       │      • If not ready by HoldAt, pauses video playback (up to MaxWaitSeconds)
       │
       ▼
[DWM Thumbnail Handoff (TransitionStart -> TransitionEnd)]
       Calls DwmRegisterThumbnail to fade in the live window interpolated along ScreenFrames.
       At TransitionEnd, releases the thumbnail, brings Antigravity to the foreground, and closes the launcher.
```

---

## 3. Custom Startup Video & Keyframes

### 3.1 Replace the Video
Place your `.mp4` / `.wmv` file inside `media/` (e.g., overwrite `media/startup.mp4`, or point `VideoPath` in `boot.json` to your file).

### 3.2 Tune Handoff Timing & Scale Keyframes
In [`boot.json`](boot.json):
* `HoldAt`: Playback pauses at this timestamp if Antigravity has not finished initializing;
* `TransitionStart` ~ `TransitionEnd`: Time span over which the live Antigravity window fades in and expands to full bounds;
* `ScreenFrames`: Defines normalized coordinates (`0.0 ~ 1.0`) of the DWM projection rectangle inside the player window; `BootGeometry` smoothly interpolates to `(0, 0, 1.0, 1.0)` using Smoothstep easing.

---

## 4. One-Click Shortcut Integration & Restore

### 4.1 One-Click Integration
Double-click **`Install-AgyBoot.cmd`** (or run `AgyBoot.exe --install`):
* Scans the current user's **Desktop** and **Start Menu** for `Antigravity.lnk`;
* Backs up original shortcuts to `.integration/backups/` and records SHA-256 hashes in `.integration/state.json`;
* Preserves the original high-res icon and redirects only the target executable to `AgyBoot.exe`.

### 4.2 100% Lossless Restore
Double-click **`Restore-Original.cmd`** (or run `AgyBoot.exe --restore`):
* Restores original `.lnk` files from `.integration/backups/` to their exact original paths and clears integration state.

---

## 5. Command-Line Arguments (CLI)

| Argument | Description |
| :--- | :--- |
| `--self-test` | Validates `boot.json`, geometry interpolation math, target Antigravity path, and startup video |
| `--install` / `--integrate` | Integrates Desktop and Start Menu shortcuts |
| `--restore` | Restores original shortcuts |
| `--status` | Prints current shortcut integration status |
| `--help` / `-h` | Shows CLI help |
| Other arguments (not prefixed with `--agy-`) | Forwarded verbatim to `Antigravity.exe` (e.g., workspace directory paths) |

---

## 6. Full Configuration Reference (`boot.json`)

```json
{
  "DisplayName": "Antigravity Hyperboot",
  "VideoPath": "media/startup.mp4",
  "TargetAppPath": "",
  "ProcessNames": [ "Antigravity" ],
  "HoldAt": 7.0,
  "TransitionStart": 7.5,
  "TransitionEnd": 9.5,
  "MaxWaitSeconds": 15.0,
  "Volume": 0.8,
  "WindowMode": "Centered",
  "PlayerWidth": 2100,
  "PlayerHeight": 1350,
  "StretchMode": "UniformToFill",
  "AdaptToAppBounds": true,
  "MatchClientToPlayer": false,
  "AutoIntegrateShortcuts": false,
  "HotStartAction": "Full",
  "ScreenFrames": [
    { "Time": 7.5, "X": 0.15, "Y": 0.15, "Width": 0.7, "Height": 0.7 },
    { "Time": 9.5, "X": 0.0,  "Y": 0.0,  "Width": 1.0, "Height": 1.0 }
  ]
}
```

---

## 7. FAQ

### Q1: Will AgyBoot break when official Antigravity updates?
No. AgyBoot relies solely on native Windows Desktop Window Manager (DWM thumbnail composition) and standard process launching without patching any Antigravity files. As long as the executable remains `Antigravity.exe` (or is specified via `TargetAppPath` in `boot.json`), it continues working across updates.

### Q2: What if DWM thumbnail registration fails on my system?
[`BootWindow.xaml.cs`](src/UI/BootWindow.xaml.cs) includes an automatic fallback: if `DwmRegisterThumbnail` or `DwmUpdateThumbnailProperties` fails, it smoothly fades out the entire launcher window opacity instead of hanging.

### Q3: How does it pair with `agy-themer`?
During cold start, if no remote debugging port flag is already present in the forwarded arguments, AgyBoot automatically appends `--remote-debugging-port=0` so Antigravity writes its active CDP port to `%APPDATA%\Antigravity\DevToolsActivePort`, allowing `agy-themer` to connect and inject themes automatically.
