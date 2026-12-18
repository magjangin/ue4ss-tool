[한국어](../docs/engine-detection.md) · [English](engine-detection.md) · [日本語](../docs-ja/engine-detection.md) · [简体中文](../docs-zh-CN/engine-detection.md)

> This is a translation of the Korean document.

# Unreal Engine Detection Algorithm

`ue4ss tool`'s [UnrealInspector.cs](file:///h:/source/repos/ue4ss%20tool/ue4ss%20tool/UnrealInspector.cs) inspects game folders in read-only mode to accurately determine Unreal Engine usage, the actual game binary, engine generation and minor version, and anti-cheat presence.

---

## 1. Project Folder Discovery (`FindProjects`)

In typical Steam game installation roots, the game executable is often not directly at the root or is nested multiple levels deep inside subfolders.

* **Maximum search depth (`MaxProjectDepth = 3`)**:
  * Uses a breadth-first search (BFS) queue to scan subfolders up to 3 levels deep from the installation root.
* **Skip list (`SkipDirs`)**:
  * To improve scan performance and avoid unnecessary I/O, the following folders are never queued:
    `Engine`, `_CommonRedist`, `__Installer`, `DirectX`, `EasyAntiCheat`, `BattlEye`, `ue4ss`, `Mods`, `Saved`, `.git`, etc.

### Project Qualification Criteria (`AsProject`)
A folder must satisfy all of the following conditions to be considered a valid UE4/UE5 project:
1. Both `Binaries` and `Content` folders exist directly under that folder.
2. Unreal packaging traces are present:
   * Either a `Content\Paks` folder exists, or
   * An `Engine` folder exists right alongside the project folder (parent directory) (supports loose-file builds).
3. A valid executable exists inside `Binaries\<Platform>` (checked in order: `Win64`, `WinGDK`, `Win32`).

---

## 2. Selecting the Actual Game Executable (`PickGameExe`)

Inside `Binaries\Win64`, various executables such as crash reporters, setup helpers, and web processes coexist. The tool picks the real game executable using a strict priority order.

### ① Excluding Helper Executables (`HelperExe` Regex)
Files matching the following pattern are excluded from candidates:
```regex
^(CrashReportClient|UnrealCEFSubProcess|EpicWebHelper|UE4PrereqSetup.*|UEPrereqSetup.*|start_protected_game|EasyAntiCheat.*|BEService.*|.*_BE|.*Setup.*|.*Installer.*|.*Uninst.*|UE3ShaderCompileWorker|ShaderCompileWorker|curl|7za?)\.exe$
```

### ② Executable Priority Order
1. **Shipping exe (`*-Win64-Shipping.exe`)**:
   * Prefers files starting with the project name (e.g., `MyGame-Win64-Shipping.exe`).
   * If the project folder name and exe name differ (e.g., folder name `Platform8` ➔ filename `Exit8-Win64-Shipping.exe`), picks the largest Shipping exe.
2. **`<ProjectName>.exe`**:
   * Standalone build executable without the Shipping suffix.
3. **Largest exe file**:
   * If neither rule above matches, treats the largest binary as the main game executable.

---

## 3. Engine Generation and Version Detection (`ReadEngineVersion`)

The engine version is the most critical criterion determining UE4SS compatibility. A two-stage detection strategy is used.

```mermaid
flowchart TD
    Start[Start inspecting actual game exe] --> Step1[Stage 1: Inspect FileVersionInfo]
    Step1 --> CheckResource{Is FILEVERSION resource<br/>within UE engine version range?}
    CheckResource -- Yes (4.0~4.27 or 5.0~5.20) --> SuccessResource[Version confirmed<br/>Source: exe version info]
    CheckResource -- No (Replaced with game-specific version) --> Step2[Stage 2: Binary byte stream scan]
    Step2 --> ScanBytes[4MB chunks + 64B overlap stream scan]
    ScanBytes --> CheckNeedle{Found '+UE5+Release-' or<br/>'+UE4+Release-'?}
    CheckNeedle -- Found --> SuccessStream[Version confirmed<br/>Source: engine branch string inside exe]
    CheckNeedle -- Not found --> Fail[Version unknown<br/>UnrealGeneration.Unknown]
```

### Stage 1: Windows File Version Resource Inspection
In default builds, Unreal Engine records the engine version (e.g., `5.3.2.0`) in the executable's `FILEVERSION` resource.
* **Plausibility check (`EngineVersion.IsPlausible`)**:
  * When Major is 4: Minor must be between `0` and `27`.
  * When Major is 5: Minor must be between `0` and `20`.
  * If the game developer overwrote the file version with an internal build number such as `1.0.8767`, this stage does not match and detection falls through to Stage 2.

### Stage 2: Binary Branch String Scan (`ScanBranchString`)
Unreal Engine embeds an engine release branch string inside the binary at build time (UE 4.2x and later).
* **Byte signatures (Needles)**:
  * UTF-16 and ASCII encodings: `+UE5+Release-`, `+UE4+Release-`
* **Chunked streaming**:
  * Reads sequentially using a `4MB` buffer to prevent memory waste.
  * Applies a **64-byte overlap**—copying the tail of the previous chunk to the front of the next chunk—so strings split across chunk boundaries are never missed.
* **Version extraction regex**:
  ```regex
  \+UE([45])\+Release-(\d)\.(\d{1,2})
  ```
  Validates the plausibility of the extracted version (e.g., `5.2`) before confirming it.

---

## 4. Unreal Engine 3 (UE3) Legacy Detection (`FindUe3`)

While UE3 is not supported by UE4SS, it is detected and displayed in the UI so users can clearly identify the game type.
* **UE3 directory markers**:
  * Presence of `Binaries\Win64` or `Binaries\Win32`.
  * Presence of a `<GameName>Game\Cooked*` structure (e.g., `CookedPC`, `CookedPCConsole`) inside the folder.

---

## 5. Additional Feature Detection

* **IoStore detection (`UsesIoStore`)**:
  * Checks whether `*.utoc` files exist inside `Content\Paks`, indicating whether UE5's next-gen container packaging (IoStore) is used.
* **Anti-cheat detection (`DetectAntiCheat`)**:
  * Inspects the install root or exe folder and detects via bit flags:
    * **EasyAntiCheat**: `EasyAntiCheat` folder or `start_protected_game.exe`
    * **BattlEye**: `BattlEye` folder or `*_BE.exe`
  * Displays a warning badge in the UI because injecting DLLs into an online game protected by anti-cheat risks account bans.
