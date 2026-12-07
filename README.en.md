# Antigravity Boot Launcher (AgyBoot)

[简体中文](README.md) | **English**

An immersive startup animation launcher and **Windows DWM live window handoff** system built for **Google Antigravity**.

> 📖 **Full Usage & Customization Guide**: See [USAGE.en.md](USAGE.en.md) (covering animation keyframes, hot-start strategies, shortcut integration, and CLI flags).  
> 🎨 **Client Artwork & Acrylic UI Theming**: UI customization lives in the companion plugin [**`agy-themer`**](https://github.com/kitsuneurin/agy-themer). When launching Antigravity, AgyBoot preserves and automatically appends `--remote-debugging-port=0` so `agy-themer` can attach seamlessly.

---

## Core Features

1. **Zero-Intrusive DWM Live Window Handoff**: Uses the Windows `dwmapi.dll` thumbnail pipeline to smoothly fade in and scale the live Antigravity window into a full-window handoff without modifying any official binaries or `.asar` files, staying **resilient across app updates**.
2. **Adaptive Window Bounds Memory**: With `AdaptToAppBounds` enabled, AgyBoot remembers the previous Antigravity window position and physical pixel size, matching the original window bounds 1:1 on the next launch.
3. **Cold-Start White-Screen Suppression**: Continuously probes the target window handle and message responsiveness (`SendMessageTimeout`), pausing at the `HoldAt` keyframe until ready to completely hide Electron's blank cold-start phase.
4. **Flexible Hot-Start Strategies**: Supports `Full` (play full animation), `FastHandoff` (skip ahead to the handoff window), and `InstantFocus` (focus immediately when already running).
5. **One-Click Shortcut Integration & Lossless Restore**: Automatically backs up Desktop and Start Menu `Antigravity.lnk` shortcuts (with SHA-256 verification and original icon preservation) and restores them cleanly at any time.

---

## Quick Start

### Requirements
* Windows 10 / Windows 11 (Per-Monitor V2 DPI aware)
* [.NET 8.0 SDK / Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) (SDK required when building from source)

### Build & Run
```powershell
# Build Release configuration
dotnet build AgyBoot.csproj -c Release

# Run headless self-test
.\bin\Release\net8.0-windows\AgyBoot.exe --self-test
```

Or double-click the helper scripts in the repository root:
* **`Launch-AgyBoot.cmd`**: Plays the boot animation and launches Antigravity (falls back to `dotnet run -c Release` if not yet compiled);
* **`Install-AgyBoot.cmd`**: Backs up and integrates Desktop / Start Menu `Antigravity.lnk` shortcuts;
* **`Restore-Original.cmd`**: Losslessly restores the original official shortcuts from backup.

### Playback Controls
* **`Esc` / `Space` / `Enter`**: Skip the remaining animation at any time and switch straight to Antigravity;
* **`M`**: Toggle mute / unmute audio (synchronized with the `🔊 M` / `🔇 M` button in the top-left corner).

---

## Project Structure

```text
AgyBoot/
├── AgyBoot.csproj              # .NET 8 WPF project file
├── app.manifest                # PerMonitorV2 DPI awareness manifest
├── boot.json                   # Core launcher configuration
├── media/startup.mp4           # Boot animation video (customizable)
├── scripts/integrate.ps1       # Shortcut backup, integration, and restore script
├── src/
│   ├── Program.cs              # Entry point, single-instance mutex, and CLI handling
│   ├── Config/
│   │   ├── BootConfig.cs       # boot.json loader and validator
│   │   └── Geometry.cs         # Smoothstep easing and ScreenFrames geometry interpolation
│   ├── Core/
│   │   └── AntigravityDetector.cs  # Executable discovery, launch, and readiness probing
│   ├── Native/
│   │   └── Win32.cs            # User32 / DWM / Kernel32 P/Invoke bindings
│   └── UI/
│       ├── BootWindow.xaml     # Borderless topmost video player window
│       └── BootWindow.xaml.cs  # Video playback, DWM thumbnail composition, and focus handoff
├── Launch-AgyBoot.cmd          # One-click launch script
├── Install-AgyBoot.cmd         # One-click shortcut integration
└── Restore-Original.cmd        # One-click shortcut restore
```

---

## Configuration Overview (`boot.json`)

| Key | Meaning | Default | Notes |
| :--- | :--- | :--- | :--- |
| `DisplayName` | Window title | `"Antigravity Hyperboot"` | Player window title |
| `VideoPath` | Startup video path | `"media/startup.mp4"` | Relative to project root or absolute path |
| `TargetAppPath` | Antigravity path | `""` | Auto-detects `%LOCALAPPDATA%`, running processes, and `ProgramFiles` when empty |
| `HoldAt` | Hold timestamp (s) | `7.0` | Video pauses here if the target window is not yet ready |
| `TransitionStart` | Handoff start (s) | `7.5` | Timestamp when the live DWM window thumbnail starts fading in |
| `TransitionEnd` | Handoff end (s) | `9.5` | Timestamp when the DWM window fills the view and receives focus |
| `MaxWaitSeconds` | Max hold timeout | `15.0` | Maximum wait timeout while held (seconds) |
| `Volume` | Audio volume | `0.8` | Range `0.0 ~ 1.0` |
| `WindowMode` | Window mode | `"Centered"` | `"Centered"` or `"Fullscreen"` |
| `PlayerWidth` / `Height` | Default dimensions | `2100` / `1350` | Initial physical pixel size when no cached bounds exist |
| `StretchMode` | Video stretch mode | `"UniformToFill"` | `"UniformToFill"` / `"Uniform"` / `"Fill"` |
| `AdaptToAppBounds` | Adapt to last bounds | `true` | Remembers and snaps to the previous Antigravity window bounds |
| `MatchClientToPlayer` | Sync client window size | `false` | Forces the Antigravity window to match the player window size |
| `HotStartAction` | Hot-start strategy | `"Full"` | `"Full"` / `"FastHandoff"` / `"InstantFocus"` |
| `ScreenFrames` | DWM handoff keyframes | `0.7 -> 1.0` | Normalized `[X, Y, Width, Height]` rectangles interpolated over time |

---

## Credits & Contributors

* **Inspiration**: DWM launch transition and boot handoff ideas inspired by [yushua0808-cpu/dragon-codex-boot](https://github.com/yushua0808-cpu/dragon-codex-boot). Thank you to the original author!
* **Contributors**:
  * **[@kitsuneurin](https://github.com/kitsuneurin)** — Project initiator, core concept, UX design, and direction
  * **Gemini** — Implementation, architectural refactoring, and open-source maintenance

---

## License & Disclaimer

* **Code License**: Source code in this repository is licensed under the [MIT License](LICENSE).
* **Media Assets**: Bundled startup video and media assets (such as `media/startup.mp4`) are included solely for demonstration and personal study. Original copyrights remain with their respective rights holders and are not granted for commercial use or redistribution; please replace them with your own licensed media for public derivatives.
* **Unofficial Notice**: This is an independent third-party community tool and is not affiliated with, endorsed by, or sponsored by Google LLC or the official Google Antigravity team. Use at your own risk.
