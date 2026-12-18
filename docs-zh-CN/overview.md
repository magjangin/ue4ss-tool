[한국어](../docs/overview.md) · [English](../docs-en/overview.md) · [日本語](../docs-ja/overview.md) · [简体中文](overview.md)

> 本文档为韩语原版的翻译。

# 概述 (Overview)

`ue4ss tool` 是一款 Windows 桌面 GUI 工具，用于在已安装的 Steam 游戏中**自动查找 Unreal Engine（Unreal Engine 4/5/3）游戏，并支持安装、更新、移除和禁用 [RE-UE4SS](https://github.com/UE4SS-RE/RE-UE4SS) 模组加载器**。

---

## 1. 要解决的问题

解决模组作者在为基于 Unreal Engine 的游戏手动安装 UE4SS 模组加载器时最常遇到的痛点。

### ① 真实游戏可执行文件隐藏在深层目录
大多数 Unreal Engine 游戏安装根目录下的 `<游戏>.exe` 并非真正的游戏本体，而只是用于显示启动画面或充当启动器的轻量级包装程序（Wrapper）。
包含真实游戏逻辑与引擎代码的二进制文件位于如下深层子路径中：
```
<安装目录>\<ProjectName>\Binaries\Win64\<ProjectName>-Win64-Shipping.exe
```
由于 UE4SS 以 DirectX/Windows API 代理 DLL（`dwmapi.dll`）方式工作，因此必须安装到**真实游戏二进制文件所在的目录**，才能在进程启动时加载。如果安装到最顶层目录则完全不起作用。

### ② 不同版本安装布局导致的混乱
UE4SS 根据版本的不同，文件夹布局存在差异：
* **最新实验版 (v3.0.1+ Experimental)**：仅将 `dwmapi.dll` 放在 exe 旁，其余本体文件（`UE4SS.dll`、`UE4SS-settings.ini`、`Mods/`）隔离在 `ue4ss\` 子文件夹中。
* **旧稳定版 (v3.0.x Stable)**：所有文件（`UE4SS.dll`、`Mods/` 等）都直接放在 exe 旁边（Flat）。
* **旧版 (v2.x)**：使用 `xinput1_3.dll` 代理。

如果将这两种布局混入同一目录，不仅会导致严重崩溃，也难以追踪实际加载了哪些模组。

### ③ 原版发行包默认禁用控制台窗口
GitHub 提供的默认 RE-UE4SS 发行版中，`UE4SS-settings.ini` 的调试/GUI 控制台设置默认关闭为 `0`：
```ini
[Debug]
ConsoleEnabled = 0
GuiConsoleEnabled = 0
GuiConsoleVisible = 0
```
这导致模组作者在安装 UE4SS 并启动游戏后，无法直观确认模组加载器是否正常运行。

### ④ 模组更新与移除时的风险
* 更新时，用户自己编写或添加到 `Mods/` 目录中的模组文件以及 `mods.txt` 配置有被覆盖丢失的风险。
* 移除时，若与游戏本体文件混放在一起，容易误删必要二进制文件，导致不得不重新验证游戏文件完整性。

---

## 2. 主要功能与优势

| 功能 | 说明 |
|---|---|
| **高速扫描** | 搜索注册表、`libraryfolders.vdf` 以及驱动器根目录保存副本，即使面对 900+ 个库也能在 1～2 秒内筛选出 Unreal 游戏 |
| **精确引擎判别** | 通过检查 exe 版本资源（`FILEVERSION`）及扫描二进制中的 `++UE5+Release-` 字符串得出准确引擎版本 |
| **智能打包管理** | 从 GitHub 实时查询并下载最新实验版与稳定版发行包，并缓存在 `%LOCALAPPDATA%` 中 |
| **安全安装 (Preflight)** | 检查与现有安装的冲突、检测正在运行的进程，并阻止向错误路径注入 |
| **控制台设置自动修补** | 安装/更新时自动将 `ConsoleEnabled`、`GuiConsoleEnabled`、`GuiConsoleVisible` 设为 `1` |
| **保留用户资产** | 更新时完整保留 `mods.txt`、`mods.json` 及现有的自定义模组目录 |
| **一键禁用** | 无需删除 DLL，仅通过重命名 `dwmapi.dll` ↔ `dwmapi.dll.disabled` 即可轻松切换 |
| **安全移除** | 仅筛选 UE4SS 相关文件并移动到 Windows 回收站（Recycle Bin）（误删也可还原） |

---

## 3. 技术栈

* **目标框架**: `.NET 10`（`net10.0-windows`）
* **语言**: C# 13
* **GUI 框架**: [Avalonia UI](https://avaloniaui.net/) 12.1.2（支持 Fluent Theme、Compiled Bindings）
* **网络 / API**: `System.Net.Http`、GitHub Releases REST API
* **文件压缩 / 操作**: `System.IO.Compression`、`Microsoft.VisualBasic.FileIO.FileSystem`（用于安全删除到回收站）
* **单元测试**: xUnit 2.9（已编写 92 个测试用例）
