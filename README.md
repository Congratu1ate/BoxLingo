# 框译（BoxLingo）

<img src="logo/BoxLingo_Brand_Assets/boxlingo_app_icon_256.png" width="96" alt="BoxLingo 图标" />

Windows 桌面端轻量级截屏翻译工具 —— 按快捷键 → 框选区域 → 原地看到译文。

> 项目背景、指标与技术方案详见 [框译BoxLingo_立项书.md](./框译BoxLingo_立项书.md)。

## 当前进度

- [x] 第 1 周：托盘常驻、全局快捷键（默认 `Ctrl+Alt+T`）、框选截屏
- [x] 第 2 周：OCR（`Windows.Media.Ocr`）+ 翻译接口（有道，可选百度）+ 完整链路
- [x] 第 3 周：悬浮结果窗、设置界面、术语保护、DPAPI 密钥加密、开机自启
- [x] 第 4 周：Release 构建、内存基线、自包含打包、CI、安装脚本

## 使用流程

1. 按快捷键（默认 `Ctrl+Alt+T`，可在设置中修改）进入框选
2. 框选完成后，截图**立即写入剪贴板**，可直接到任意应用 `Ctrl+V` 粘贴
3. 随后弹出小提示，自行选择：
   - **翻译 (Enter)**：对截取区域 OCR 并翻译，弹出原文/译文悬浮窗
   - **仅截图 (Esc)**：只保留截图到剪贴板，不翻译

## 技术栈

C# / .NET 10 / WinForms；全局快捷键 `RegisterHotKey`；截屏 `CopyFromScreen`；OCR `Windows.Media.Ocr`；翻译有道 API（可选百度）；密钥 DPAPI 加密。

## 目录结构

```
src/BoxLingo/          应用主项目
  App/                 托盘与应用上下文
  Capture/             框选遮罩、截屏
  Config/              配置（JSON + DPAPI）
  Hotkeys/             快捷键解析与注册
  Native/              Win32 P/Invoke
  Ocr/                 离线 OCR
  Platform/            开机自启等平台能力
  Result/              悬浮结果窗
  Settings/            设置界面
  Text/                术语保护与文本清理
  Translation/         翻译接口
tests/BoxLingo.Tests   单元测试
installer/             Inno Setup 安装脚本
```

## 构建与运行

```powershell
# 开发运行（需 .NET 10 SDK）
dotnet run --project src/BoxLingo

# 单元测试
dotnet test BoxLingo.sln
```

> 运行后程序驻留系统托盘，按 `Ctrl+Alt+T`（默认）框选截屏；截图自动复制到剪贴板，可选是否翻译；右键托盘图标进入设置或退出。

## 打包与安装

```powershell
# 自包含单文件（无需安装 .NET 运行时）
dotnet publish src/BoxLingo/BoxLingo.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish/win-x64
```

产物为 `publish/win-x64/BoxLingo.exe`（自包含，约 135 MB）。安装包脚本见 [installer/BoxLingo.iss](./installer/BoxLingo.iss)，用 [Inno Setup](https://jrsoftware.org/isinfo.php) 编译生成安装程序。

## 内存基线（Release，启动空闲）

| 指标 | 实测 | 目标 |
|---|---|---|
| 专用工作集（Private Working Set） | ~8.8 MB | ≤ 50 MB（上限 163 MB） |

> 数据为启动后空闲测量；连续翻译 50 次后的内存待实测。

## 品牌资产

Logo 与图标位于 [`logo/BoxLingo_Brand_Assets`](logo/BoxLingo_Brand_Assets)（含 SVG 源文件、PNG 与多尺寸 `BoxLingo.ico`）。
应用图标、托盘图标、窗口图标与安装包图标均使用其中的 `BoxLingo.ico`。

调色板：Midnight navy `#0B1026`、Technology blue `#246BDE`、Active green `#00D98B`、Off-white `#F8FAFC`。
