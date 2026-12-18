[한국어](../docs/architecture.md) · [English](../docs-en/architecture.md) · [日本語](../docs-ja/architecture.md) · [简体中文](architecture.md)

> 本文档为韩语原版的翻译。

# 系统架构 (Architecture)

`ue4ss tool` 采用将基于 Avalonia UI 的表示层与领域逻辑（Steam 探测、Unreal 分析、UE4SS 生命周期）清晰分离的架构设计。

---

## 1. 架构分层结构

```mermaid
graph TD
    subgraph UI_Layer [表示层]
        MW[MainWindow.axaml / .cs]
        CD[ConfirmDialog.cs]
        CV[Converters.cs]
    end

    subgraph Service_Layer [编排层]
        US[UnrealScanner]
        UG[UnrealGame]
    end

    subgraph Domain_Layer [引擎与 Steam 探测层]
        UI[UnrealInspector]
        SL[SteamLibraries]
        SC[SteamCatalog]
    end

    subgraph Lifecycle_Layer [UE4SS 生命周期层]
        UR[Ue4ssReleases]
        UIn[Ue4ssInstaller]
        USt[Ue4ssState]
        USet[Ue4ssSettings]
    end

    MW --> US
    MW --> UR
    MW --> UIn
    MW --> CD
    US --> SL
    US --> SC
    US --> UI
    US --> USt
    UIn --> USt
    UIn --> USet
```

---

## 2. 核心数据流水线

### ① 扫描流水线 (Scan Pipeline)

当用户点击 **`스캔 시작`（开始扫描）** 时，扫描会在后台任务（`Task.Run`）中执行：

```mermaid
sequenceDiagram
    autonumber
    actor User as 用户
    participant UI as MainWindow
    participant Scanner as UnrealScanner
    participant Steam as SteamLibraries / SteamCatalog
    participant Inspector as UnrealInspector
    participant State as Ue4ssState

    User->>UI: 点击「스캔 시작」(开始扫描)
    UI->>Scanner: Scan(customRoots, onProgress)
    Scanner->>Steam: FindCommonFolders()
    Note over Steam: 搜索注册表、libraryfolders.vdf、<br/>根目录保存副本
    Scanner->>Steam: LoadAllNames() (解析 .acf)
    
    loop 并行检查各个游戏文件夹
        Scanner->>Inspector: Inspect(gameDir)
        Note over Inspector: 检查 Binaries/Content<br/>选定 Shipping exe<br/>判别引擎版本/反作弊
        Scanner->>State: Inspect(exeDir)
        Note over State: 检查 dwmapi.dll 及布局
    end
    
    Scanner-->>UI: 返回 ScanResult
    UI->>UI: ApplyFilter() 并刷新游戏列表
```

### ② 安装与更新流水线 (Install & Update Pipeline)

```mermaid
sequenceDiagram
    autonumber
    actor User as 用户
    participant UI as MainWindow
    participant Releases as Ue4ssReleases
    participant Installer as Ue4ssInstaller
    participant Dialog as ConfirmDialog
    participant Settings as Ue4ssSettings

    User->>UI: 选择安装包后点击「安装/更新」
    UI->>Releases: EnsureDownloadedAsync(pkg)
    Note over Releases: 从 GitHub 下载或<br/>返回 %LOCALAPPDATA% 缓存
    UI->>Installer: Preflight(zipPath, exeDir)
    Note over Installer: 预检文件冲突与运行状态
    UI->>Dialog: ConfirmInstallAsync(report)
    Dialog-->>User: 显示待写入/待保留文件确认窗口
    User->>Dialog: 确认「继续安装」
    Dialog-->>UI: 批准 (true)
    UI->>Installer: Install(zipPath, exeDir, preserveUserFiles)
    Note over Installer: 解压 zip + 保留现有模组文件
    Installer->>Settings: ForceConsoleOn(iniPath)
    Note over Settings: 写入 ConsoleEnabled, GuiConsoleEnabled,<br/>GuiConsoleVisible = 1
    UI->>UI: 刷新状态并通知完成
```

---

## 3. 核心模块职责与接口

### 1) 表示层
* **`MainWindow.axaml / .cs`**:
  * 触发异步扫描并渲染状态栏（进度、游戏总数、各引擎统计）。
  * 通过 `FilterCombo`（UE5、UE4、UE3、已安装、未安装、反作弊等）执行客户端筛选。
  * 操作按钮：安装/更新、禁用切换、安全移除、快捷方式（打开 Mods 文件夹、打开 ini、打开日志）。
* **`ConfirmDialog.cs`**:
  * 运行时通过代码构建的 Avalonia 模态窗口。在安装/更新/移除前展示受影响的文件列表并请求用户确认。
* **`Converters.cs`**:
  * `Ue4ssSupportConverter`：根据支持状态映射 UI 徽章样式（绿/黄/红）。

### 2) 领域与 Steam 层
* **`SteamLibraries.cs`**:
  * 从注册表（`HKCU\Software\Valve\Steam`、`HKLM\SOFTWARE\WOW6432Node\Valve\Steam`）获取基础路径。
  * 解析所有库的 `libraryfolders.vdf`，收集其他驱动器库及 `steamapps\common` 目录。
  * `FindPreservedGameFolders()`：自动检测在驱动器根目录（如 `D:\GameName`）单独备份的非 Steam Unreal 保存副本目录。
* **`SteamCatalog.cs`**:
  * 映射 `steamapps\appmanifest_<appid>.acf` 中的 `installdir` 与 `name`，用官方商店游戏标题替代原始文件夹名称显示。
* **`UnrealInspector.cs`**:
  * 以只读方式检查文件夹，判定 Unreal 项目结构、真实 Shipping exe、引擎代际/版本及反作弊。

### 3) UE4SS 管理层
* **`Ue4ssState.cs`**:
  * 检测游戏 exe 目录中是否安装了 UE4SS（检查 `dwmapi.dll` 版本资源的产品名称是否为 `UE4SS Injection Proxy`）。
  * 判别布局（`Subfolder`、`Flat`、`LegacyXinput`）。
  * 根据是否存在 `.disabled` 扩展名返回启用/禁用状态。
* **`Ue4ssReleases.cs`**:
  * 调用 RE-UE4SS GitHub API（`api.github.com/repos/UE4SS-RE/RE-UE4SS/releases`）。
  * 获取稳定版（v3.0.1）和实验版（`experimental-latest`）列表并管理下载缓存。
* **`Ue4ssInstaller.cs`**:
  * 分析 zip 布局并安全解压到目标文件夹。
  * 检查游戏进程是否正在运行（`Process.GetProcessesByName`）。
  * 移除时通过 `Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile/DeleteDirectory` 安全移动到 **Windows 回收站**。
* **`Ue4ssSettings.cs`**:
  * 解析 `UE4SS-settings.ini` 的 `[Debug]` 节，强制将调试和 GUI 控制台窗口设置启用为 `1`。

## 代码审计记录 (2026-11-23)

对全部源码（约 2,000 行）和 94 个测试进行检查的结果与措施：

* **已应用重构**
  * `Ue4ssSettings`：将 `ForceConsoleOn/Off(path)` 中重复实现的 BOM 处理、读取与写入合并到 `Rewrite` 辅助方法中（行为完全一致）。
  * `MainWindow`：将安装/移除/切换中复制粘贴了 3 份的“游戏正在运行”守卫逻辑合并为 `IsGameRunningAsync`，将 `Open`/`OpenText` 合并为 `Launch`。
* **瓶颈改进**
  * `Ue4ssReleases.FetchAsync`：将实验版与稳定版 GitHub 发布请求由顺序执行改为通过 `Task.WhenAll` 并发请求（保持顺序），列表加载等待时间约缩短一半。
* **检查后保持原样**
  * `UnrealInspector.ScanBranchString`：4 MiB 分块 + 64 字节重叠设计合理，且仅在版本资源无法解析时才调用，因此保持不变。
  * `UnrealScanner`：已通过按文件夹 `Parallel.ForEach` 实现并行化。
  * `Ue4ssSettings` 的 On/Off 文本修补循环在键缺失时是否插入的行为不同（On 插入，Off 不插入），因此未强行合并。
* **验证**：`dotnet test` 94 个测试通过，Release 构建 0 警告。未进行游戏内（GUI 实机）复验。
