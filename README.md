# 框译（BoxLingo）

<img src="logo/BoxLingo_Brand_Assets/boxlingo_app_icon_256.png" width="96" alt="BoxLingo 图标" />

Windows 桌面端轻量级截屏翻译工具 —— 按快捷键 → 框选区域 → 原地看到译文。

> 项目背景、指标与技术方案详见 [框译BoxLingo_立项书.md](./框译BoxLingo_立项书.md)。

## 当前进度

- [x] 第 1 周：托盘常驻、全局快捷键（默认 `Ctrl+Alt+T`）、框选截屏
- [x] 第 2 周：OCR（`Windows.Media.Ocr`）+ 翻译接口（有道，可选百度）+ 完整链路
- [x] 第 3 周：悬浮结果窗、设置界面、术语保护、DPAPI 密钥加密、开机自启
- [x] 第 4 周：Release 构建、内存基线、自包含打包、CI、安装脚本

## 更新日志

### v0.3.2

- 修复涂鸦/矩形/椭圆批注后复制到剪贴板的仍是原图的问题：复制改为使用带批注的图像
- 「复制」「保存」「钉住」均包含批注；翻译的 OCR 仍使用未批注的原图

### v0.3.1

- 修复译文面板高度：改用只读 TextBox 的真实排版测高，不再在 150% DPI 下少算一行导致译文被截断
- 译文面板高度随内容自适应；屏幕空间不足时显示竖向滚动条，不再溢出
- 译文面板定位避让「选区 ∪ 工具栏」，窄选区时不再遮住工具栏
- OCR 识别小字前自动放大（最多 3 倍，按像素预算与引擎最大边长限制）；仍识别不到时回退原图
- 翻译框末尾附加 OCR 识别到的原文，方便对照

### v0.3.0

- 全新设置界面：品牌渐变头部、圆角卡片、自定义输入框 / 按钮 / 开关，150% DPI 正常缩放
- 托盘右键菜单品牌风格：白底圆角、浅蓝悬停、图标、快捷键右对齐
- 新增截图批注：画笔、矩形、椭圆；颜色对话框支持任意 RGB 颜色
- 新增「粗细」滑块浮层：1–20 px 拖动实时调整线宽，滚轮微调，右侧色块换色
- 新增「钉住」：把带批注的截图钉在桌面（置顶、可拖动、右键取消钉住、双击关闭）
- 批注随截图一起复制 / 保存 / 钉住

### v0.2.0

- 框选遮罩重写为 QQ 截屏风格：8 个手柄缩放、拖动移动、顶部尺寸条、底部工具栏（翻译 / 保存 / 复制 / 取消 / 完成）
- 框选后截图自动写入剪贴板；是否翻译由用户选择
- 翻译引擎切换为有道（默认，v3 签名），百度保留为备选
- 术语保护改为 `[[BL0]]` 占位符适配有道；增加有道请求节流（1.2s）
- 翻译结果在选区旁侧面板显示（右 → 左 → 上/下），遮罩保持打开可继续调整选区
- 译文可鼠标选中并 `Ctrl+C` 复制
- 修复框选整屏变紫、私用区占位符被有道破坏等问题
- 更新品牌图标（透明背景贴边）

## 使用流程

1. 按快捷键（默认 `Ctrl+Alt+T`，可在设置中修改）进入框选，拖动鼠标圈出区域
2. 选区带 8 个手柄：拖动手柄调整大小、拖动选区内部移动；顶部显示 `宽 × 高`
3. 选区确定后**自动写入剪贴板**（移动/调整后自动更新），可直接到任意应用 `Ctrl+V` 粘贴
4. 选区下方工具栏：
   - **画笔 / 矩形 / 椭圆**：点选工具后在选区内拖动画出批注（再次点同一工具退出绘制）；批注会随截图一起复制 / 保存 / 钉住
   - **粗细**：弹出 1–20 的滑块浮层（拖动滑块实时调整，也可滚轮微调），右侧色块可点开换色；对画笔 / 矩形 / 椭圆都生效
   - **颜色**：打开颜色对话框选择任意 RGB 颜色（按钮左侧色点显示当前颜色）
   - **钉住**：把带批注的截图钉在桌面（置顶窗口，可拖动；右键「取消钉住」或双击关闭）
   - **翻译**：对选区 OCR 并翻译，译文面板显示在**选区右侧**（右侧放不下则左侧；左右都狭窄则选上/下方）；遮罩保持打开，可继续调整选区或再次翻译；面板高度随译文内容自适应，空间不足时显示滚动条；**译文末尾附上识别到的原文**
   - 译文文本**可鼠标选中并 `Ctrl+C` 复制**（只读文本框，右键也有复制菜单）
   - **保存**：另存为 PNG 文件
   - **复制**：把当前选区重新复制到剪贴板
   - **取消 (Esc)**：关闭框选，不翻译
   - **完成 (Enter)**：保留截图并关闭（截图已在剪贴板）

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
