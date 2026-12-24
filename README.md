# 框译（BoxLingo）

Windows 桌面端轻量级截屏翻译工具 —— 按快捷键 → 框选区域 → 原地看到译文。

> 项目背景、指标与技术方案详见 [框译BoxLingo_立项书.md](./框译BoxLingo_立项书.md)。

## 当前进度

- [x] 第 1 周：托盘常驻、全局快捷键（默认 `Ctrl+Alt+T`）、框选截屏、截屏预览
- [ ] 第 2 周：接入 OCR（`Windows.Media.Ocr`）与翻译接口
- [ ] 第 3 周：悬浮窗、设置界面、术语保护
- [ ] 第 4 周：性能与兼容性测试、打包 v1.0

## 技术栈

C# / .NET 10 / WinForms；全局快捷键 `RegisterHotKey`；截屏 `CopyFromScreen`。

## 目录结构

```
src/BoxLingo/        应用主项目
  App/               托盘与应用上下文
  Capture/           框选遮罩、截屏、预览窗
  Config/            配置（JSON）
  Hotkeys/           快捷键解析与注册
  Native/            Win32 P/Invoke
tests/BoxLingo.Tests 单元测试
```

## 构建与运行

```powershell
dotnet build BoxLingo.sln
dotnet run --project src/BoxLingo
```

> 运行后程序驻留系统托盘，按 `Ctrl+Alt+T`（默认）框选截屏；右键托盘图标可退出。

## 测试

```powershell
dotnet test BoxLingo.sln
```
