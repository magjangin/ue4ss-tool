[한국어](../docs/development-guide.md) · [English](../docs-en/development-guide.md) · [日本語](../docs-ja/development-guide.md) · [简体中文](development-guide.md)

> 本文档为韩语原版的翻译。

# 开发与测试指南 (Development Guide)

本文档面向希望在本地环境中构建、运行、测试以及扩展 `ue4ss tool` 功能的开发者。

---

## 1. 开发环境要求

* **操作系统**: Windows 10 版本 1809 及以上，或 Windows 11（x64）
* **SDK**: [.NET 10 SDK](https://dotnet.microsoft.com/download)
* **推荐 IDE**: Visual Studio 2026 / 2022 最新版或 VS Code（安装 C# Dev Kit 扩展）

---

## 2. 构建与运行

### 构建解决方案
```powershell
dotnet build "ue4ss tool.slnx"
```

### 运行应用程序
```powershell
dotnet run --project "ue4ss tool/ue4ss tool.csproj"
```

---

## 3. 单元测试 (xUnit)

`Ue4ssTool.Tests` 项目包含共 92 个单元测试，无需真实安装游戏即可通过模拟文件系统（`FakeLibrary`）快速、安全地验证所有探测与安装逻辑。

### 运行全部测试
```powershell
dotnet test "ue4ss tool.slnx"
```

### 测试套件结构

| 测试文件 | 验证项目 |
|---|---|
| [FakeLibrary.cs](file:///h:/source/repos/ue4ss%20tool/Ue4ssTool.Tests/FakeLibrary.cs) | 在临时文件夹中生成 Steam 库（`steamapps/common`、`libraryfolders.vdf`、`appmanifest`）及虚拟游戏目录树（UE4/5/3）的测试夹具 |
| [DetectionTests.cs](file:///h:/source/repos/ue4ss%20tool/Ue4ssTool.Tests/DetectionTests.cs) | 项目根目录搜索、Shipping exe 优先级判定、IoStore 及反作弊检测 |
| [EngineVersionTests.cs](file:///h:/source/repos/ue4ss%20tool/Ue4ssTool.Tests/EngineVersionTests.cs) | `FILEVERSION` 解析、4MB 分块与 64B 重叠字节流扫描、损坏二进制异常处理 |
| [InstallerTests.cs](file:///h:/source/repos/ue4ss%20tool/Ue4ssTool.Tests/InstallerTests.cs) | Zip 分析、Preflight 冲突验证、更新时保留用户模组、禁用切换、回收站删除验证 |
| [Ue4ssSettingsTests.cs](file:///h:/source/repos/ue4ss%20tool/Ue4ssTool.Tests/Ue4ssSettingsTests.cs) | ini 文件的 BOM 保留、换行符保留、`[Debug]` 节中控制台设置强制修改 |
| [Ue4ssStateTests.cs](file:///h:/source/repos/ue4ss%20tool/Ue4ssTool.Tests/Ue4ssStateTests.cs) | `dwmapi.dll` 产品名称检查、Subfolder vs Flat 布局判别、`.disabled` 状态识别 |
| [ReleaseTests.cs](file:///h:/source/repos/ue4ss%20tool/Ue4ssTool.Tests/ReleaseTests.cs) | GitHub 发布 JSON 解析及安装包识别逻辑验证 |

---

## 4. Avalonia UI 开发注意事项

* **编译绑定 (`AvaloniaUseCompiledBindingsByDefault`)**:
  * [ue4ss tool.csproj](file:///h:/source/repos/ue4ss%20tool/ue4ss%20tool/ue4ss%20tool.csproj) 中开启了 `<AvaloniaUseCompiledBindingsByDefault>true</AvaloniaUseCompiledBindingsByDefault>`。
  * 在 XAML 中进行数据绑定时必须显式指定 `x:DataType`，以便在编译期校验有效性。
* **UI 线程与异步操作**:
  * 目录扫描或大型二进制字节流搜索必须在后台线程（`Task.Run`）中执行，以免阻塞 UI。
  * 进度状态更新必须通过 `Dispatcher.UIThread.Post(...)` 分发回主线程。
* **Internal 成员访问**:
  * 核心逻辑（`UnrealInspector`、`Ue4ssInstaller` 等）的许多内部辅助成员均声明为 `internal`，可通过 `[assembly: InternalsVisibleTo("Ue4ssTool.Tests")]` 在测试项目中直接访问并验证。
