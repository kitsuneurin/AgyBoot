# 反重力动画启动器 (AgyBoot)

**简体中文** | [English](README.en.md)

专为 **Google Antigravity** 打造的沉浸式启动动画引导器与 **Windows DWM 实时窗口无缝交接**系统。

> 📖 **完整使用与定制手册**：请参阅 [USAGE.md](USAGE.md)（含动画关键帧配置、热启动策略、快捷方式接管与 CLI 参数说明）。  
> 🎨 **客户端立绘与毛玻璃美化**：界面美化已拆分为独立项目 [**`agy-themer`**](https://github.com/kitsuneurin/agy-themer) 插件；AgyBoot 在拉起 Antigravity 时会保留并自动附加 `--remote-debugging-port=0` 调试端口参数，可与 `agy-themer` 无缝配合。

---

## 核心特性

1. **零侵入 DWM 实时窗口交接**：通过 Windows `dwmapi.dll` 缩略图通道将就绪后的 Antigravity 真实窗口平滑淡入并放大至全窗口交接，不修改官方任何二进制或 `.asar` 文件，**免疫软件版本更新**。
2. **自适应历史窗口记忆**：开启 `AdaptToAppBounds` 后，自动记录上次 Antigravity 窗口的位置与物理像素尺寸，下次启动动画 1:1 严丝合缝贴合原窗口。
3. **冷启动防白屏挂起**：实时探测窗口句柄与消息响应性（`SendMessageTimeout`），未就绪时在 `HoldAt` 关键帧暂停等待，彻底隐藏 Electron 冷启动白屏阶段。
4. **多种热启动策略**：支持 `Full`（完整动画）、`FastHandoff`（快进至交接段）与 `InstantFocus`（已运行时秒级呼出）。
5. **快捷方式一键接管与无损还原**：自动备份桌面与开始菜单中的 `Antigravity.lnk`（含 SHA-256 记录与原生图标保留），随时一键恢复原状。

---

## 快速开始

### 环境要求
* Windows 10 / Windows 11（Per-Monitor V2 DPI 感知）
* [.NET 8.0 SDK / Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0)（源码构建需 SDK）

### 构建与运行
```powershell
# 编译 Release 版本
dotnet build AgyBoot.csproj -c Release

# 运行无头自检
.\bin\Release\net8.0-windows\AgyBoot.exe --self-test
```

或者直接双击根目录脚本：
* **`Launch-AgyBoot.cmd`**：启动动画并拉起 Antigravity（未编译时自动回退 `dotnet run -c Release`）；
* **`Install-AgyBoot.cmd`**：备份并接管桌面 / 开始菜单的 `Antigravity.lnk`；
* **`Restore-Original.cmd`**：从备份无损恢复官方原始快捷方式。

### 播放快捷键
* **`Esc` / `Space` / `Enter`**：随时跳过启动动画，立即切入 Antigravity；
* **`M`**：切换静音 / 恢复音量（左上角显示 `🔊 M` / `🔇 M` 状态按钮）。

---

## 项目结构

```text
AgyBoot/
├── AgyBoot.csproj              # .NET 8 WPF 项目配置
├── app.manifest                # PerMonitorV2 DPI 感知清单
├── boot.json                   # 启动器核心配置文件
├── media/startup.mp4           # 启动动画视频（可自行替换）
├── scripts/integrate.ps1       # 快捷方式备份、接管与还原脚本
├── src/
│   ├── Program.cs              # 入口、单实例互斥锁与 CLI 参数处理
│   ├── Config/
│   │   ├── BootConfig.cs       # boot.json 配置加载与校验
│   │   └── Geometry.cs         # Smoothstep 缓动与 ScreenFrames 几何插值
│   ├── Core/
│   │   └── AntigravityDetector.cs  # 可执行文件探测、进程拉起与窗口就绪检测
│   ├── Native/
│   │   └── Win32.cs            # User32 / DWM / Kernel32 P/Invoke 封装
│   └── UI/
│       ├── BootWindow.xaml     # 无边框置顶播放窗口
│       └── BootWindow.xaml.cs  # 视频播放、DWM 缩略图合成与焦点交接逻辑
├── Launch-AgyBoot.cmd          # 一键启动脚本
├── Install-AgyBoot.cmd         # 一键接管快捷方式
└── Restore-Original.cmd        # 一键还原快捷方式
```

---

## 配置文件概览 (`boot.json`)

| 配置项 | 含义 | 默认值 | 说明 |
| :--- | :--- | :--- | :--- |
| `DisplayName` | 窗口标题 | `"Antigravity Hyperboot"` | 播放器窗口标题 |
| `VideoPath` | 启动视频路径 | `"media/startup.mp4"` | 相对项目目录或绝对路径 |
| `TargetAppPath` | Antigravity 路径 | `""` | 留空自动探测 `%LOCALAPPDATA%`、运行中进程与 `ProgramFiles` |
| `HoldAt` | 挂起等待秒数 | `7.0` | 目标窗口未就绪时视频暂停在该时间点 |
| `TransitionStart` | 开始交接秒数 | `7.5` | DWM 真实窗口缩略图开始淡入的时间点 |
| `TransitionEnd` | 完成交接秒数 | `9.5` | DWM 窗口完全铺满并移交焦点的时间点 |
| `MaxWaitSeconds` | 最大等待超时 | `15.0` | 挂起等待超时保护（秒） |
| `Volume` | 视频音量 | `0.8` | 取值范围 `0.0 ~ 1.0` |
| `WindowMode` | 窗口模式 | `"Centered"` | `"Centered"` 居中窗口 / `"Fullscreen"` 全屏 |
| `PlayerWidth` / `Height` | 默认尺寸 | `2100` / `1350` | 无历史缓存时的初始物理像素宽高 |
| `StretchMode` | 视频适配模式 | `"UniformToFill"` | `"UniformToFill"` / `"Uniform"` / `"Fill"` |
| `AdaptToAppBounds` | 贴合历史窗口 | `true` | 记忆并吸附 Antigravity 上次窗口位置与尺寸 |
| `MatchClientToPlayer` | 强制同步窗口尺寸 | `false` | 是否把 Antigravity 窗口强制调整为播放器尺寸 |
| `HotStartAction` | 热启动策略 | `"Full"` | `"Full"` / `"FastHandoff"` / `"InstantFocus"` |
| `ScreenFrames` | DWM 过渡关键帧 | `0.7 -> 1.0` | 归一化矩形 `[X, Y, Width, Height]` 随时间的线性+缓动插值 |

---

## 致谢与贡献 (Credits & Contributors)

* **灵感参考**：本项目在 DWM 启动过渡与引导设计思路上参考了 [yushua0808-cpu/dragon-codex-boot](https://github.com/yushua0808-cpu/dragon-codex-boot)，在此向原作者表示感谢！
* **项目贡献者**：
  * **[@kitsuneurin](https://github.com/kitsuneurin)** — 项目发起人、核心创意、体验设计与方向主导
  * **Gemini** — 代码实现、架构重构与开源工程维护

---

## License & 免责声明

* **代码协议**：本项目源代码基于 [MIT License](LICENSE) 开源。
* **媒体素材**：仓库内的启动视频等媒体资源（如 `media/startup.mp4`）仅作项目展示与个人学习演示用途，其原版权归对应权利人所有，不随代码一并授予商业使用或二次倒卖许可；如需公开发布衍生版本，建议替换为自有授权素材。
* **非官方声明**：本项目为独立的第三方社区工具，与 Google LLC 及 Google Antigravity 官方团队无任何隶属、合作或官方背书关系。使用本软件所涉及的风险由使用者自行承担。
