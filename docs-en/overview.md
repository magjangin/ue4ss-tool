[한국어](../docs/overview.md) · [English](overview.md) · [日本語](../docs-ja/overview.md) · [简体中文](../docs-zh-CN/overview.md)

> This is a translation of the Korean document.

# Overview

`ue4ss tool` is a Windows desktop GUI tool that **automatically discovers Unreal Engine (Unreal Engine 4/5/3) games among installed Steam games and lets you install, update, uninstall, and disable the [RE-UE4SS](https://github.com/UE4SS-RE/RE-UE4SS) mod loader**.

---

## 1. Problems Solved

It resolves the most common pitfalls modders face when manually installing the UE4SS mod loader into Unreal Engine games.

### ① Deep Location of the Actual Game Executable
In the vast majority of Unreal Engine games, the `<Game>.exe` in the installation root folder is not the actual game binary, but a lightweight wrapper that shows a splash screen or acts as a launcher.
The binary containing the actual game logic and engine code sits in a deep subpath such as:
```
<InstallFolder>\<ProjectName>\Binaries\Win64\<ProjectName>-Win64-Shipping.exe
```
Because UE4SS operates as a DirectX/Windows API proxy DLL (`dwmapi.dll`), it must be installed in **the folder where the actual game binary resides** so that it loads when the process starts. Installing it in the top-level folder has no effect whatsoever.

### ② Confusion Across Version-Specific Install Layouts
UE4SS uses different folder layouts depending on its version:
* **Latest experimental (v3.0.1+ Experimental)**: Places only `dwmapi.dll` next to the exe and isolates the rest (`UE4SS.dll`, `UE4SS-settings.ini`, `Mods/`) under the `ue4ss\` subfolder.
* **Older stable (v3.0.x Stable)**: Places all files (`UE4SS.dll`, `Mods/`, etc.) side-by-side next to the exe (Flat).
* **Legacy (v2.x)**: Uses the `xinput1_3.dll` proxy.

If both layouts get mixed into one folder, severe crashes occur or it becomes difficult to track which mods are actually loading.

### ③ Console Window Disabled in Vanilla Releases
In the default RE-UE4SS releases distributed on GitHub, the debug/GUI console settings in `UE4SS-settings.ini` are turned off (`0`) by default:
```ini
[Debug]
ConsoleEnabled = 0
GuiConsoleEnabled = 0
GuiConsoleVisible = 0
```
Because of this, even after a modder installs UE4SS and launches the game, there is no immediate visual way to confirm whether the mod loader is working properly.

### ④ Risks When Updating or Removing Mods
* During updates, custom mod files inside `Mods/` or `mods.txt` settings written or added by the user risk being overwritten and lost.
* When uninstalling, if UE4SS files are mixed with game files, accidentally deleting a required binary forces a game file integrity verification.

---

## 2. Key Features and Benefits

| Feature | Description |
|---|---|
| **High-speed scan** | Searches the registry, `libraryfolders.vdf`, and preserved copies at drive roots to extract only Unreal games out of 900+ libraries in 1–2 seconds |
| **Precise engine detection** | Derives the exact engine version by inspecting the exe version resource (`FILEVERSION`) and scanning binary `++UE5+Release-` strings |
| **Smart packaging** | Queries and downloads the latest experimental and stable releases from GitHub in real time and caches them in `%LOCALAPPDATA%` |
| **Safe installation (Preflight)** | Checks for conflicts with existing installs, detects running processes, and blocks injection into invalid paths |
| **Automatic console patching** | Automatically sets `ConsoleEnabled`, `GuiConsoleEnabled`, and `GuiConsoleVisible` to `1` during install/update |
| **User asset preservation** | Preserves `mods.txt`, `mods.json`, and existing custom mod directories intact during updates |
| **One-click disable** | Easily toggles by renaming `dwmapi.dll` ↔ `dwmapi.dll.disabled` without deleting the DLL |
| **Safe removal** | Picks only UE4SS-related files and moves them to the Windows Recycle Bin (recoverable if removed by mistake) |

---

## 3. Tech Stack

* **Target framework**: `.NET 10` (`net10.0-windows`)
* **Language**: C# 13
* **GUI framework**: [Avalonia UI](https://avaloniaui.net/) 12.1.2 (Fluent Theme, Compiled Bindings enabled)
* **Networking / API**: `System.Net.Http`, GitHub Releases REST API
* **File compression / manipulation**: `System.IO.Compression`, `Microsoft.VisualBasic.FileIO.FileSystem` (for safe deletion to Recycle Bin)
* **Unit tests**: xUnit 2.9 (92 test cases built)
