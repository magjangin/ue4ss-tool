[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> This is a translation of the Korean README. Linked documents are written in Korean.

# 🎮 ue4ss tool

<div align="center">

<img src="ue4ss tool/Assets/icon.png" width="128" height="128" alt="ue4ss tool icon" />
<br/><br/>

![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![Avalonia UI](https://img.shields.io/badge/Avalonia%20UI-12.2.1-8B5CF6?logo=avalonia&logoColor=white)
![Platform](https://img.shields.io/badge/Platform-Windows-0078D6?logo=windows&logoColor=white)
![Version](https://img.shields.io/badge/Version-v0.1.4-0EA5E9)
![Tests](https://img.shields.io/badge/Tests-105%20passed-brightgreen?logo=xunit&logoColor=white)

**A Windows desktop tool that automatically finds Unreal Engine (UE4/UE5/UE3) games installed through Steam<br/>and installs, updates and manages the [RE-UE4SS](https://github.com/UE4SS-RE/RE-UE4SS) mod loader in one click**

[sister project: [steam-game-tool](https://github.com/magjangin/steam-game-tool) (Unity Mono/IL2CPP detector and MelonLoader installer)]

</div>

---

> [!IMPORTANT]
> **Why is this tool needed?**
>
> In Unreal Engine games, the `<game>.exe` directly under the installation folder is not the actual game but only a launcher. The actual game engine and binary live in a deep subpath such as `<install folder>\<project>\Binaries\Win64\<project>-Win64-Shipping.exe`.
>
> UE4SS works as a proxy DLL (`dwmapi.dll`), so it only loads correctly when installed in **the folder that contains the actual game exe**. **`ue4ss tool` accurately finds the actual game binary location across many Steam libraries and sets up the mod loader safely.**

---

## ✨ Key features

* ⚡ **Ultra-fast library scan**: Searches the Windows registry, Steam `libraryfolders.vdf` and preserved copies at drive roots, and quickly extracts only the Unreal Engine games out of hundreds of games within 1–2 seconds.
* 🎯 **Precise engine version detection**: Analyzes the executable's `FILEVERSION` resource and the `++UE5+Release-` / `++UE4+Release-` branch strings inside the binary (4MB stream chunks + 64B overlap) to determine the exact engine version (UE 4.0–5.8).
* 📦 **Automatic GitHub release integration**: Queries the latest stable release (v3.0.1) and the experimental release (experimental-latest) of [RE-UE4SS](https://github.com/UE4SS-RE/RE-UE4SS) through the GitHub API for one-click download and local caching.
* 🛠️ **Debug & GUI console management**: The `ConsoleEnabled`, `GuiConsoleEnabled` and `GuiConsoleVisible` values in `UE4SS-settings.ini`, which default to `0` (off) in the vanilla package, are automatically fixed to `1` on install/update, and you can toggle **「콘솔 끄기/켜기」 (Console off/on)** in one click from the management panel at any time.
* 🛡️ **Safe installation (Preflight Check)**: Prevents conflicts with an existing installation layout, protects other mods' DLLs, and blocks installation while the game is running.
* 🔄 **Smart updates & mod asset preservation**: Updates only the core mod loader files and safely keeps your own mod folders, `mods.txt`, `mods.json` and settings files.
* 📴 **One-click disable (off/on)**: Without deleting any files, toggles the proxy DLL name between `dwmapi.dll` ↔ `dwmapi.dll.disabled` to restore the vanilla state instantly.
* 🗑️ **Safe removal to the Recycle Bin**: Never touches the game's own files; picks out only the UE4SS-related files and moves them to the Windows Recycle Bin (can be restored at any time).
* 🚨 **Anti-cheat warning badge**: Detects whether EasyAntiCheat (EAC) or BattlEye is used and warns in advance about the risk of online account bans.

---

## 🚀 Quick start

### Requirements
* **Operating system**: Windows 10 version 1809 or later, or Windows 11 (x64)
* **Runtime/SDK**: [.NET 10 SDK](https://dotnet.microsoft.com/download)

### How to run

```powershell
# Clone the repository
git clone https://github.com/magjangin/ue4ss-tool.git
cd ue4ss-tool

# Run the application
dotnet run --project "ue4ss tool/ue4ss tool.csproj"
```

### Basic usage
1. Click **「스캔 시작」 (Start scan)**: Scans all Steam libraries and external preserved copies.
2. Choose a **「보기 필터」 (View filter)**: Filters games by UE5 / UE4 / UE3 / UE4SS installed / not installed / anti-cheat.
3. **Select a game**: In the right panel, check the engine version, the actual game exe location, whether IoStore is used, and UE4SS compatibility.
4. **Select a UE4SS package, then 「설치」 (Install)**: Downloads the package from GitHub, shows a confirmation window listing the files to be installed, then installs it safely.
5. **Management**: Games that already have it installed are easily managed with the **「업데이트」 (Update)**, **「끄기/켜기」 (Off/On)**, **「콘솔 끄기/켜기」 (Console off/on)**, **「제거 (휴지통)」 (Remove (Recycle Bin))** and **「설정 파일 / Mods 폴더 / 로그 열기」 (Open settings file / Mods folder / log)** buttons.

---

## 📊 UE4SS version support

Based on the official RE-UE4SS releases:

| Engine version | Stable (v3.0.1) | Latest experimental (experimental-latest) | Notes |
|---|:---:|:---:|---|
| **UE3, UE 4.6 and earlier** | ✗ | ✗ | Not supported by UE4SS (information display only) |
| **UE 4.7 ~ 4.10** | ✗ | **✓** | Experimental required |
| **UE 4.11 ~ 5.3** | **✓** | **✓** | Supported by both stable and experimental |
| **UE 5.4 ~ 5.8** | ✗ | **✓** | Experimental required (latest UE5 support) |
| **Development/test builds** | ✗ | **✓** | Non-Shipping binaries |

> [!TIP]
> The default choice is the **latest experimental release**, which has the widest support range. When you select a game that already has it installed, the package matching the installed layout is selected automatically.

---

## 📁 Package layouts

The file layout differs depending on the UE4SS version, and the tool tells them apart and manages them automatically.

| Layout | Folder structure | Applies to |
|---|---|---|
| **Subfolder** | `dwmapi.dll` + `ue4ss\UE4SS.dll`, `ue4ss\UE4SS-settings.ini`, `ue4ss\Mods\` | Latest experimental |
| **Flat (next to the exe)** | `dwmapi.dll`, `UE4SS.dll`, `UE4SS-settings.ini`, `Mods\` all next to the exe | Old stable v3.0.x |
| **Legacy** | `xinput1_3.dll` + `UE4SS.dll` | Legacy v2.x (detection only) |

---

## 📚 Detailed documentation

Documents on the detailed internal workings and development can be found in **[`docs/`](docs/README.md)**:

* **[Overview and problems solved](docs/overview.md)**: Launcher binary vs actual Shipping binary, how proxy injection works
* **[System architecture](docs/architecture.md)**: Layer structure and scan/install data flow diagrams (Mermaid diagrams)
* **[Unreal Engine detection algorithm](docs/engine-detection.md)**: BFS project search, exe priority, 4MB stream byte scan
* **[UE4SS lifecycle management](docs/ue4ss-lifecycle.md)**: Pre-install conflict check (Preflight), forced enabling of settings, deletion to the Recycle Bin
* **[Development and testing guide](docs/development-guide.md)**: How to build, structure of the 105 xUnit unit tests, and contribution guide

---

## 🧪 Running the tests

105 xUnit tests are provided, written on top of a mock Steam library (`FakeLibrary`) environment.

```powershell
dotnet test "ue4ss tool.slnx"
```

```text
통과!  - 실패: 0, 통과: 105, 건너뜀: 0, 전체: 105, 기간: ~450 ms - Ue4ssTool.Tests.dll (net10.0)
```

---

## 🔒 Safety guarantees

* **Read-only scan**: The scan never modifies or runs any game files.
* **Prior user approval**: Before writing or deleting files, a confirmation window shows the list of affected files, and the tool proceeds only if you approve.
* **Recycle Bin preservation**: Removing the mod loader does not delete permanently; files are safely moved to the Windows Recycle Bin.
* **No administrator rights needed**: All Steam library operations work with normal user rights.

