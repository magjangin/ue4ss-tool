[한국어](../docs/ue4ss-lifecycle.md) · [English](ue4ss-lifecycle.md) · [日本語](../docs-ja/ue4ss-lifecycle.md) · [简体中文](../docs-zh-CN/ue4ss-lifecycle.md)

> This is a translation of the Korean document.

# UE4SS Lifecycle Management

`ue4ss tool` safely manages the entire lifecycle of the mod loader, from downloading releases to installation, config patching, updating, disabling, and safe removal.

---

## 1. Release Discovery & Download Caching (`Ue4ssReleases`)

* **GitHub REST API integration**:
  * Queries the latest stable and experimental tags from the official RE-UE4SS repository (`https://api.github.com/repos/UE4SS-RE/RE-UE4SS/releases`).
  * Designed so previously downloaded packages can be used immediately even during network outages or offline sessions.
* **Local cache path**:
  ```
  %LOCALAPPDATA%\ue4ss tool\packages\
  ```
  Already downloaded zip files are reused from the local cache without re-downloading.

### Supported Engine Matrix

| Engine Version | Stable (v3.0.1) | Latest Experimental (experimental-latest) | Recommended Choice |
|---|:---:|:---:|:---:|
| **UE 4.7 ~ 4.10** | ✗ | **✓** | Experimental |
| **UE 4.11 ~ 5.3** | **✓** | **✓** | Experimental or Stable |
| **UE 5.4 ~ 5.8** | ✗ | **✓** | Experimental |
| **Dev/Test builds (Non-Shipping)** | ✗ | **✓** | Experimental |

---

## 2. Package Layouts

Depending on the UE4SS release version, the structure inside the archive and installed folder differs:

```
[Latest Experimental - Subfolder layout]
<GameExeDir>/
  ├── <Game>-Win64-Shipping.exe
  ├── dwmapi.dll                     # Injection proxy DLL
  └── ue4ss/
      ├── UE4SS.dll                  # Core engine
      ├── UE4SS-settings.ini         # Settings file
      └── Mods/                      # Mods directory
          ├── mods.txt
          └── ...

[Older Stable - Flat layout]
<GameExeDir>/
  ├── <Game>-Win64-Shipping.exe
  ├── dwmapi.dll                     # Injection proxy DLL
  ├── UE4SS.dll                      # Next to exe
  ├── UE4SS-settings.ini             # Next to exe
  └── Mods/                          # Next to exe
```

---

## 3. Pre-Install Validation (`Preflight`)

Before installing, [Ue4ssInstaller.Preflight](file:///h:/source/repos/ue4ss%20tool/ue4ss%20tool/Ue4ssInstaller.cs) checks for conflicts so existing game files or settings are never broken. If a conflict is found, it throws `InstallBlockedException` and aborts:

1. **Running game check**:
   * If the game exe is running, replacing DLLs would trigger `Access Denied`, so installation is blocked immediately.
2. **Preventing mixed layouts**:
   * Installing a Subfolder package where a Flat layout is already installed (or vice versa) mixes the two layouts and causes crashes, so installation is blocked and the user is guided to remove the existing install first.
3. **Protecting third-party proxy DLLs**:
   * If `dwmapi.dll` already exists in the folder but its ProductName is not `UE4SS Injection Proxy` (e.g., ReShade or another third-party wrapper), installation is blocked so important external files are not overwritten.
4. **Path traversal prevention**:
   * Checks that relative paths inside the zip archive do not escape above (`..`) the installation folder.

---

## 4. Automatic Debug & GUI Console Patching (`Ue4ssSettings`)

Default RE-UE4SS release packages have the console windows disabled, making it hard to confirm mod loading status. On install and update, the tool automatically enables these settings via [Ue4ssSettings.cs](file:///h:/source/repos/ue4ss%20tool/ue4ss%20tool/Ue4ssSettings.cs).

* **Target keys (`ConsoleKeys`)**:
  ```ini
  [Debug]
  ConsoleEnabled = 1
  GuiConsoleEnabled = 1
  GuiConsoleVisible = 1
  ```
* **Non-destructive patching**:
  * Automatically detects and preserves UTF-8 BOM presence.
  * Preserves existing line endings (`\r\n` or `\n`).
  * Never touches comments (`;`, `#`) or other settings; only replaces the three keys above with `1`.
  * Automatically inserts the `[Debug]` section and keys if they are missing.

---

## 5. Updates & Mod Preservation Mechanism

Protects user-created or added mods from being wiped when updating to a newer version of UE4SS:
* **Preserved files (`UserFiles`)**:
  * `UE4SS-settings.ini` (with the 3 console-enable settings automatically forced to 1)
  * `Mods/mods.txt`
  * `Mods/mods.json`
  * User's **custom mod subfolders** not included in the vanilla package
* Users can also uncheck **`기존 설정 파일 및 모드 목록 유지` ("Keep existing settings file and mod list")** in the confirmation dialog (`ConfirmDialog`) to reset to clean default files.

---

## 6. Disabling (Off/On)

When you want to launch the game in a vanilla state, you can stop injection in one click without completely deleting the mod loader:
* **Disable**:
  Renames `dwmapi.dll` ➔ `dwmapi.dll.disabled`.
  The Windows loader no longer loads the proxy DLL, so the game launches vanilla.
* **Enable**:
  Restores `dwmapi.dll.disabled` ➔ `dwmapi.dll`.

---

## 7. Safe Removal (Move to Recycle Bin)

Instead of permanently deleting via `File.Delete`, [Ue4ssInstaller.Uninstall](file:///h:/source/repos/ue4ss%20tool/ue4ss%20tool/Ue4ssInstaller.cs) moves items to the **Windows Recycle Bin**:

* **Subfolder layout**:
  * Moves only `dwmapi.dll` and the `ue4ss\` folder to the Recycle Bin.
* **Flat layout**:
  * Because files coexist in the same folder as the game, a strict whitelist check is applied:
    * Definite items: `UE4SS.dll`, `UE4SS.pdb`, `UE4SS-settings.ini`, `UE4SS.log`, `Mods/`, `UE4SS_Signatures`, `MemberVariableLayout.ini`, `VTableLayout.ini`, `UE4SS_ObjectDump.txt`
    * Conditional items (`MarkedFlatItems`): `README.md`, `Changelog.md`, `API.txt`, `LICENSE`, etc. are deleted **only if the beginning of the file contains the word `"UE4SS"`**.
* Core game binaries and engine assets required to run the game are never touched.
