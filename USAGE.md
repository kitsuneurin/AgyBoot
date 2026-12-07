# 反重力动画启动器 (AgyBoot) 使用与定制手册

**简体中文** | [English](USAGE.en.md)

> **项目定位**：专为 **Google Antigravity** 打造的轻量化、零侵入启动动画与 Windows DWM 实时窗口无缝交接启动器。  
> 如需客户端三栏立绘与毛玻璃界面美化，请配合独立的 [**`agy-themer`**](https://github.com/kitsuneurin/agy-themer) 插件使用。

---

## 目录
1. [快速入门](#1-快速入门)
2. [DWM 窗口交接流程](#2-dwm-窗口交接流程)
3. [替换启动视频与自定义关键帧](#3-替换启动视频与自定义关键帧)
4. [快捷方式一键接管与无损还原](#4-快捷方式一键接管与无损还原)
5. [命令行参数 (CLI)](#5-命令行参数-cli)
6. [配置文件全参数说明 (boot.json)](#6-配置文件全参数说明-bootjson)
7. [常见问题 (FAQ)](#7-常见问题-faq)

---

## 1. 快速入门

### 1.1 编译与直接启动
1. 确保已安装 [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)（或直接使用发布包中的 `AgyBoot.exe`）；
2. 在项目根目录执行构建：
   ```powershell
   dotnet build AgyBoot.csproj -c Release
   ```
3. 双击 **`Launch-AgyBoot.cmd`**（或运行 `bin/Release/net8.0-windows/AgyBoot.exe`）：
   * 窗口自动居中（或自动对齐上次记录的 Antigravity 窗口尺寸与位置）；
   * 默认采用 `UniformToFill` 等比裁切填满播放 [`media/startup.mp4`](media/startup.mp4)；
   * 后台静默拉起 Antigravity，并在窗口稳定就绪后通过 DWM 缩略图平滑淡入并移交焦点。

### 1.2 播放期间快捷键与交互
* **`Esc` / `Space` / `Enter`**：立即跳过剩余动画，直接切入 Antigravity；
* **`M` 键 / 左上角音量按钮**：随时静音或恢复音频；
* **鼠标左键拖动**（`Centered` 模式下）：可微调启动器窗口位置。

---

## 2. DWM 窗口交接流程

```text
[启动 AgyBoot]
       │
       ├─▶ ① 前台：按历史缓存尺寸或 boot.json 创建无边框置顶窗口并播放视频
       │
       ├─▶ ② 后台：检查是否已有 Antigravity 窗口运行（热启动检查）
       │      • 未运行：自动探测路径并附加 --remote-debugging-port=0 拉起主程序
       │      • 已运行：按 HotStartAction 执行 Full / FastHandoff / InstantFocus
       │
       ├─▶ ③ 就绪探测：每 200ms 检测主窗口句柄与 SendMessageTimeout 响应性
       │      • 连续稳定 >= 0.4s 判定为渲染就绪
       │      • 若到达 HoldAt 仍未就绪，则暂停画面等待（最长等待 MaxWaitSeconds）
       │
       ▼
[DWM 缩略图交接 (TransitionStart -> TransitionEnd)]
       调用 DwmRegisterThumbnail 将真实窗口画面按 ScreenFrames 几何插值淡入，
       到达 TransitionEnd 时释放缩略图、置前 Antigravity 并关闭启动器。
```

---

## 3. 替换启动视频与自定义关键帧

### 3.1 替换视频
将新的 `.mp4` / `.wmv` 文件放入 `media/` 目录（例如覆盖 `media/startup.mp4`，或修改 `boot.json` 中的 `VideoPath`）。

### 3.2 调整交接时间轴与缩放关键帧
在 [`boot.json`](boot.json) 中：
* `HoldAt`：如果 Antigravity 还没启动完，视频最多播放到这里暂停等待；
* `TransitionStart` ~ `TransitionEnd`：真实 Antigravity 窗口开始淡入到完全铺满的区间；
* `ScreenFrames`：定义 DWM 投影矩形在播放器窗口内的归一化坐标（`0.0 ~ 1.0`），`BootGeometry` 会结合 Smoothstep 缓动曲线平滑放大到 `(0, 0, 1.0, 1.0)`。

---

## 4. 快捷方式一键接管与无损还原

### 4.1 一键接管
双击 **`Install-AgyBoot.cmd`**（或运行 `AgyBoot.exe --install`）：
* 自动扫描当前用户**桌面**与**开始菜单**中的 `Antigravity.lnk`；
* 将原始快捷方式备份至 `.integration/backups/`，并在 `.integration/state.json` 记录 SHA-256 哈希；
* 保留原有高清图标，仅将目标重定向到 `AgyBoot.exe`。

### 4.2 一键 100% 无损还原
双击 **`Restore-Original.cmd`**（或运行 `AgyBoot.exe --restore`）：
* 从 `.integration/backups/` 按原路径还原原始 `.lnk` 文件并清理安装状态。

---

## 5. 命令行参数 (CLI)

| 参数 | 作用 |
| :--- | :--- |
| `--self-test` | 校验 `boot.json`、几何插值数学模型、Antigravity 目标路径与视频文件 |
| `--install` / `--integrate` | 接管桌面与开始菜单快捷方式 |
| `--restore` | 还原原始快捷方式 |
| `--status` | 查看当前快捷方式指向状态 |
| `--help` / `-h` | 显示命令行帮助 |
| 其他参数（非 `--agy-` 前缀） | 原样透传给 `Antigravity.exe`（例如传入工作区目录路径） |

---

## 6. 配置文件全参数说明 (`boot.json`)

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

## 7. 常见问题 (FAQ)

### Q1: Antigravity 官方版本更新后，启动器会失效吗？
不会。AgyBoot 基于 Windows 系统原生的桌面窗口管理器（DWM 缩略图合成）与标准进程拉起，不修改 Antigravity 本身任何文件。只要官方可执行文件名仍为 `Antigravity.exe` 即可持续工作；若安装路径特殊，可在 `boot.json` 的 `TargetAppPath` 中手动指定。

### Q2: 如果我的电脑不支持或 DWM 缩略图注册失败怎么办？
[`BootWindow.xaml.cs`](src/UI/BootWindow.xaml.cs) 内置了降级回退逻辑：当 `DwmRegisterThumbnail` 或 `DwmUpdateThumbnailProperties` 返回失败时，会自动切换为整个播放器窗口的平滑透明度淡出交接，不会卡死。

### Q3: 怎么和 `agy-themer` 界面美化配合？
AgyBoot 在冷启动 `Antigravity.exe` 时若检测到参数中未显式指定调试端口，会自动附加 `--remote-debugging-port=0`，使 Antigravity 自动将本地 CDP 端口写入 `%APPDATA%\Antigravity\DevToolsActivePort`，`agy-themer` 即可直接连入完成美化注入。
