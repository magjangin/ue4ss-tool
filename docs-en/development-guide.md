[한국어](../docs/development-guide.md) · [English](development-guide.md) · [日本語](../docs-ja/development-guide.md) · [简体中文](../docs-zh-CN/development-guide.md)

> This is a translation of the Korean document.

# Development and Testing Guide

This document is a guide for developers who want to build, run, test, and extend `ue4ss tool` in a local environment.

---

## 1. Development Environment Requirements

* **OS**: Windows 10 version 1809 or later, or Windows 11 (x64)
* **SDK**: [.NET 10 SDK](https://dotnet.microsoft.com/download)
* **Recommended IDE**: Latest Visual Studio 2026 / 2022 or VS Code (with the C# Dev Kit extension)

---

## 2. Building and Running

### Build the solution
```powershell
dotnet build "ue4ss tool.slnx"
```

### Run the application
```powershell
dotnet run --project "ue4ss tool/ue4ss tool.csproj"
```

---

## 3. Unit Tests (xUnit)

The `Ue4ssTool.Tests` project includes 92 unit tests that quickly and safely verify all detection and installation logic through a mock filesystem (`FakeLibrary`) without requiring real game installations.

### Run all tests
```powershell
dotnet test "ue4ss tool.slnx"
```

### Test suite structure

| Test File | What It Verifies |
|---|---|
| [FakeLibrary.cs](file:///h:/source/repos/ue4ss%20tool/Ue4ssTool.Tests/FakeLibrary.cs) | Fixture that generates a Steam library (`steamapps/common`, `libraryfolders.vdf`, `appmanifest`) and virtual game trees (UE4/5/3) in a temp folder |
| [DetectionTests.cs](file:///h:/source/repos/ue4ss%20tool/Ue4ssTool.Tests/DetectionTests.cs) | Project root discovery, Shipping exe priority rules, IoStore and anti-cheat detection |
| [EngineVersionTests.cs](file:///h:/source/repos/ue4ss%20tool/Ue4ssTool.Tests/EngineVersionTests.cs) | `FILEVERSION` parsing, 4MB chunk and 64B overlap byte-stream scanning, malformed binary exception handling |
| [InstallerTests.cs](file:///h:/source/repos/ue4ss%20tool/Ue4ssTool.Tests/InstallerTests.cs) | Zip inspection, Preflight conflict verification, user mod preservation on update, disable toggle, Recycle Bin deletion checks |
| [Ue4ssSettingsTests.cs](file:///h:/source/repos/ue4ss%20tool/Ue4ssTool.Tests/Ue4ssSettingsTests.cs) | BOM preservation, line-ending preservation, forced console key updates inside `[Debug]` section of ini files |
| [Ue4ssStateTests.cs](file:///h:/source/repos/ue4ss%20tool/Ue4ssTool.Tests/Ue4ssStateTests.cs) | `dwmapi.dll` ProductName inspection, Subfolder vs Flat layout classification, `.disabled` state identification |
| [ReleaseTests.cs](file:///h:/source/repos/ue4ss%20tool/Ue4ssTool.Tests/ReleaseTests.cs) | GitHub release JSON parsing and package identification logic |

---

## 4. Avalonia UI Development Notes

* **Compiled bindings (`AvaloniaUseCompiledBindingsByDefault`)**:
  * `<AvaloniaUseCompiledBindingsByDefault>true</AvaloniaUseCompiledBindingsByDefault>` is enabled in [ue4ss tool.csproj](file:///h:/source/repos/ue4ss%20tool/ue4ss%20tool/ue4ss%20tool.csproj).
  * When data-binding in XAML, you must specify `x:DataType` so bindings are validated at compile time.
* **UI thread and asynchronous work**:
  * Directory scans and large binary byte-stream scans must run on background threads (`Task.Run`) so the UI never freezes.
  * Progress updates must always be dispatched back to the main thread via `Dispatcher.UIThread.Post(...)`.
* **Accessing internal members**:
  * Many internal helpers in core logic (`UnrealInspector`, `Ue4ssInstaller`, etc.) are declared `internal`, and can be accessed and tested directly from the test project via `[assembly: InternalsVisibleTo("Ue4ssTool.Tests")]`.
