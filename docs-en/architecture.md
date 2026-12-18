[한국어](../docs/architecture.md) · [English](architecture.md) · [日本語](../docs-ja/architecture.md) · [简体中文](../docs-zh-CN/architecture.md)

> This is a translation of the Korean document.

# System Architecture

`ue4ss tool` is designed with a clear separation between the Avalonia UI presentation layer and domain logic (Steam discovery, Unreal analysis, UE4SS lifecycle).

---

## 1. Architecture Layer Structure

```mermaid
graph TD
    subgraph UI_Layer [Presentation Layer]
        MW[MainWindow.axaml / .cs]
        CD[ConfirmDialog.cs]
        CV[Converters.cs]
    end

    subgraph Service_Layer [Orchestration Layer]
        US[UnrealScanner]
        UG[UnrealGame]
    end

    subgraph Domain_Layer [Engine & Steam Detection Layer]
        UI[UnrealInspector]
        SL[SteamLibraries]
        SC[SteamCatalog]
    end

    subgraph Lifecycle_Layer [UE4SS Lifecycle Layer]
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

## 2. Core Data Pipelines

### ① Scan Pipeline

When the user clicks **`스캔 시작` (Start scan)**, scanning runs in a background task (`Task.Run`):

```mermaid
sequenceDiagram
    autonumber
    actor User as User
    participant UI as MainWindow
    participant Scanner as UnrealScanner
    participant Steam as SteamLibraries / SteamCatalog
    participant Inspector as UnrealInspector
    participant State as Ue4ssState

    User->>UI: Click "Start scan"
    UI->>Scanner: Scan(customRoots, onProgress)
    Scanner->>Steam: FindCommonFolders()
    Note over Steam: Scan registry, libraryfolders.vdf,<br/>and drive-root preserved copies
    Scanner->>Steam: LoadAllNames() (parse .acf)
    
    loop Inspect each game folder in parallel
        Scanner->>Inspector: Inspect(gameDir)
        Note over Inspector: Inspect Binaries/Content<br/>Pick Shipping exe<br/>Detect engine version/anti-cheat
        Scanner->>State: Inspect(exeDir)
        Note over State: Inspect dwmapi.dll and layout
    end
    
    Scanner-->>UI: Return ScanResult
    UI->>UI: ApplyFilter() and refresh game list
```

### ② Install & Update Pipeline

```mermaid
sequenceDiagram
    autonumber
    actor User as User
    participant UI as MainWindow
    participant Releases as Ue4ssReleases
    participant Installer as Ue4ssInstaller
    participant Dialog as ConfirmDialog
    participant Settings as Ue4ssSettings

    User->>UI: Select package and click "Install/Update"
    UI->>Releases: EnsureDownloadedAsync(pkg)
    Note over Releases: Download from GitHub or<br/>return %LOCALAPPDATA% cache
    UI->>Installer: Preflight(zipPath, exeDir)
    Note over Installer: Pre-check file conflicts and running state
    UI->>Dialog: ConfirmInstallAsync(report)
    Dialog-->>User: Show confirmation dialog of files to write/preserve
    User->>Dialog: Confirm "Proceed with install"
    Dialog-->>UI: Approved (true)
    UI->>Installer: Install(zipPath, exeDir, preserveUserFiles)
    Note over Installer: Extract zip + preserve existing mod files
    Installer->>Settings: ForceConsoleOn(iniPath)
    Note over Settings: Set ConsoleEnabled, GuiConsoleEnabled,<br/>GuiConsoleVisible = 1
    UI->>UI: Refresh status and notify completion
```

---

## 3. Core Module Responsibilities and Interfaces

### 1) Presentation Layer
* **`MainWindow.axaml / .cs`**:
  * Triggers asynchronous scans and renders the status bar (progress, total game count, per-engine statistics).
  * Client-side filtering via `FilterCombo` (UE5, UE4, UE3, Installed, Not Installed, Anti-cheat, etc.).
  * Action buttons: Install/Update, Disable toggle, Safe uninstall, Shortcuts (open Mods folder, open ini, open log).
* **`ConfirmDialog.cs`**:
  * An Avalonia modal window constructed in code at runtime. Previews the list of affected files on install/update/uninstall and requests user confirmation.
* **`Converters.cs`**:
  * `Ue4ssSupportConverter`: Maps UI badge styles (green/yellow/red) based on support status.

### 2) Domain & Steam Layer
* **`SteamLibraries.cs`**:
  * Obtains the base Steam path from the registry (`HKCU\Software\Valve\Steam`, `HKLM\SOFTWARE\WOW6432Node\Valve\Steam`).
  * Parses `libraryfolders.vdf` across all libraries to collect additional drive libraries and `steamapps\common` folders.
  * `FindPreservedGameFolders()`: Automatically detects non-Steam Unreal preserved copy folders backed up separately at drive roots (e.g., `D:\GameName`).
* **`SteamCatalog.cs`**:
  * Maps `installdir` and `name` from `steamapps\appmanifest_<appid>.acf` to display official store game titles instead of raw folder names.
* **`UnrealInspector.cs`**:
  * Inspects folders in read-only mode to determine Unreal project structure, actual Shipping exe, engine generation/version, and anti-cheat.

### 3) UE4SS Management Layer
* **`Ue4ssState.cs`**:
  * Detects whether UE4SS is installed in the game exe folder (verifies whether `dwmapi.dll`'s version resource ProductName is `UE4SS Injection Proxy`).
  * Identifies the layout (`Subfolder`, `Flat`, `LegacyXinput`).
  * Returns enabled/disabled state based on the presence of the `.disabled` extension.
* **`Ue4ssReleases.cs`**:
  * Queries the RE-UE4SS GitHub API (`api.github.com/repos/UE4SS-RE/RE-UE4SS/releases`).
  * Retrieves stable (v3.0.1) and experimental (`experimental-latest`) release lists and manages the download cache.
* **`Ue4ssInstaller.cs`**:
  * Analyzes zip layout and safely extracts into the target folder.
  * Checks whether the game process is running (`Process.GetProcessesByName`).
  * On uninstall, safely moves files to the **Windows Recycle Bin** using `Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile/DeleteDirectory`.
* **`Ue4ssSettings.cs`**:
  * Parses the `[Debug]` section of `UE4SS-settings.ini` and forces debug and GUI console window settings to `1`.

## Code Audit Log (2026-11-23)

Results and actions from inspecting the entire codebase (~2,000 lines) and 94 tests:

* **Refactors applied**
  * `Ue4ssSettings`: Consolidated duplicate BOM handling, reading, and writing in `ForceConsoleOn/Off(path)` into a `Rewrite` helper (identical behavior).
  * `MainWindow`: Consolidated the "game is running" guard copy-pasted 3 times across install/uninstall/toggle into `IsGameRunningAsync`, and merged `Open`/`OpenText` into `Launch`.
* **Bottleneck improvements**
  * `Ue4ssReleases.FetchAsync`: Changed experimental and stable GitHub release requests from sequential → concurrent via `Task.WhenAll` (preserving order). Cut list-loading wait time roughly in half.
* **Inspected and kept as-is**
  * `UnrealInspector.ScanBranchString`: The 4 MiB chunk + 64-byte overlap design is sound and is only called when version resource lookup cannot resolve the version, so it was left untouched.
  * `UnrealScanner`: Already parallelized per folder via `Parallel.ForEach`.
  * The On/Off text-patching loops in `Ue4ssSettings` differ in whether missing keys are inserted (On inserts, Off does not), so they were intentionally not merged.
* **Verification**: 94 `dotnet test` cases passed, 0 Release build warnings. In-game (live GUI) re-verification was not performed.
