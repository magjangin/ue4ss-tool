[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> 本文是韩文 README 的翻译。

# 🎮 ue4ss tool

<div align="center">

<img src="ue4ss tool/Assets/icon.png" width="128" height="128" alt="ue4ss tool icon" />
<br/><br/>

![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![Avalonia UI](https://img.shields.io/badge/Avalonia%20UI-12.2.2-8B5CF6?logo=avalonia&logoColor=white)
![Platform](https://img.shields.io/badge/Platform-Windows-0078D6?logo=windows&logoColor=white)
![Version](https://img.shields.io/badge/Version-v0.1.4-0EA5E9)
![Tests](https://img.shields.io/badge/Tests-105%20passed-brightgreen?logo=xunit&logoColor=white)

**自动找出通过 Steam 安装的 Unreal Engine（UE4/UE5/UE3）游戏，<br/>并一键安装、更新和管理 [RE-UE4SS](https://github.com/UE4SS-RE/RE-UE4SS) 模组加载器的 Windows 桌面工具**

[sister project: [steam-game-tool](https://github.com/magjangin/steam-game-tool)（Unity Mono/IL2CPP 判别工具及 MelonLoader 安装程序）]

</div>

---

> [!IMPORTANT]
> **为什么需要这个工具？**
>
> 在 Unreal Engine 游戏中，安装目录下的 `<游戏>.exe` 并不是真正的本体，而只是一个启动器。真正的游戏引擎和二进制文件位于 `<安装目录>\<项目>\Binaries\Win64\<项目>-Win64-Shipping.exe` 这样较深的子路径中。
>
> UE4SS 以代理 DLL（`dwmapi.dll`）的方式工作，因此必须安装到 **真正的游戏 exe 所在的文件夹** 中才能正常加载。**`ue4ss tool` 会在众多 Steam 库中准确找出真正的游戏二进制文件位置，并安全地配置模组加载器。**

---

## ✨ 核心功能

* ⚡ **超高速库扫描**：搜索 Windows 注册表、Steam `libraryfolders.vdf` 以及驱动器根目录下的保存副本，在 1～2 秒内从数百款游戏中快速提取出 Unreal Engine 游戏。
* 🎯 **精确的引擎版本判别**：分析可执行文件的 `FILEVERSION` 资源以及二进制文件中的 `++UE5+Release-` / `++UE4+Release-` 分支字符串（4MB 流式分块 + 64B 重叠），判别准确的引擎版本（UE 4.0～5.8）。
* 📦 **自动对接 GitHub 发布版**：通过 GitHub API 查询 [RE-UE4SS](https://github.com/UE4SS-RE/RE-UE4SS) 的最新稳定版（v3.0.1）和实验版（experimental-latest），支持一键下载和本地缓存。
* 🛠️ **调试 & GUI 控制台管理**：原版安装包中 `UE4SS-settings.ini` 的 `ConsoleEnabled`、`GuiConsoleEnabled`、`GuiConsoleVisible` 默认值为 `0`（关闭），安装／更新时会自动固定为 `1`；在管理面板中可随时一键切换 **「콘솔 끄기/켜기」（关闭／开启控制台）**。
* 🛡️ **安全安装（Preflight Check）**：防止与现有安装布局冲突，保护其他模组的 DLL，并在游戏运行时阻止安装。
* 🔄 **智能更新 & 保留模组资源**：只更新核心模组加载器文件，安全保留用户自建的模组文件夹以及 `mods.txt`、`mods.json` 和设置文件。
* 📴 **一键禁用（关闭／开启）**：无需删除文件，通过在 `dwmapi.dll` ↔ `dwmapi.dll.disabled` 之间切换代理 DLL 的名称，立即恢复到原版状态。
* 🗑️ **安全移除到回收站（Recycle Bin）**：完全不动游戏本体文件，只挑出与 UE4SS 相关的文件移动到 Windows 回收站（随时可以还原）。
* 🚨 **反作弊警告徽章**：检测是否使用了 EasyAntiCheat（EAC）或 BattlEye，提前警告在线账号被封禁的风险。

---

## 🚀 快速开始

### 环境要求
* **操作系统**：Windows 10 版本 1809 及以上，或 Windows 11（x64）
* **运行时／SDK**：[.NET 10 SDK](https://dotnet.microsoft.com/download)

### 运行方法

```powershell
# 克隆仓库
git clone https://github.com/magjangin/ue4ss-tool.git
cd ue4ss-tool

# 运行应用程序
dotnet run --project "ue4ss tool/ue4ss tool.csproj"
```

### 基本使用步骤
1. 点击 **「스캔 시작」（开始扫描）**：扫描所有 Steam 库和外部保存副本。
2. 选择 **「보기 필터」（显示筛选）**：按 UE5 / UE4 / UE3 / 已安装 UE4SS / 未安装 / 反作弊筛选游戏。
3. **选择游戏**：在右侧面板中确认引擎版本、真正的游戏 exe 位置、是否使用 IoStore 以及 UE4SS 兼容性。
4. **选择 UE4SS 安装包后点击「설치」（安装）**：从 GitHub 获取安装包，经过将要安装的文件确认窗口后安全安装。
5. **管理**：已安装的游戏可以通过 **「업데이트」（更新）**、**「끄기/켜기」（关闭／开启）**、**「콘솔 끄기/켜기」（关闭／开启控制台）**、**「제거 (휴지통)」（移除（回收站））**、**「설정 파일 / Mods 폴더 / 로그 열기」（打开设置文件／Mods 文件夹／日志）** 按钮轻松管理。

---

## 📊 UE4SS 版本支持范围

以 RE-UE4SS 官方发布版为准：

| 引擎版本 | 稳定版 (v3.0.1) | 最新实验版 (experimental-latest) | 备注 |
|---|:---:|:---:|---|
| **UE3、UE 4.6 及以下** | ✗ | ✗ | UE4SS 不支持（仅显示信息） |
| **UE 4.7 ~ 4.10** | ✗ | **✓** | 必须使用实验版 |
| **UE 4.11 ~ 5.3** | **✓** | **✓** | 稳定版和实验版均支持 |
| **UE 5.4 ~ 5.8** | ✗ | **✓** | 必须使用实验版（支持最新 UE5） |
| **开发／测试构建** | ✗ | **✓** | Non-Shipping 二进制文件 |

> [!TIP]
> 默认选择支持范围最广的 **最新实验版**。选择已安装的游戏时，会自动选择与已安装结构一致的安装包。

---

## 📁 安装包布局

不同 UE4SS 版本的文件布局各不相同，工具会自动区分并加以管理。

| 布局 | 文件夹结构 | 对应版本 |
|---|---|---|
| **Subfolder（子文件夹）** | `dwmapi.dll` + `ue4ss\UE4SS.dll`、`ue4ss\UE4SS-settings.ini`、`ue4ss\Mods\` | 最新实验版 |
| **Flat（exe 旁）** | `dwmapi.dll`、`UE4SS.dll`、`UE4SS-settings.ini`、`Mods\` 全部位于 exe 旁 | 旧稳定版 v3.0.x |
| **Legacy** | `xinput1_3.dll` + `UE4SS.dll` | 旧版 v2.x（仅支持检测） |

---

## 📚 详细文档（Documentation）

有关内部工作原理和开发的详细文档，请参阅 **[`docs-zh-CN/`](docs-zh-CN/README.md)**：

* **[概述与要解决的问题](docs-zh-CN/overview.md)**：启动器二进制文件 vs 真正的 Shipping 二进制文件，代理注入原理
* **[系统架构](docs-zh-CN/architecture.md)**：分层结构以及扫描／安装数据流图（Mermaid 图）
* **[Unreal Engine 判别算法](docs-zh-CN/engine-detection.md)**：BFS 项目搜索、exe 优先级、4MB 流式字节扫描
* **[UE4SS 生命周期管理](docs-zh-CN/ue4ss-lifecycle.md)**：预先冲突检查（Preflight）、强制启用设置、删除到回收站
* **[开发与测试指南](docs-zh-CN/development-guide.md)**：构建方法、105 个 xUnit 单元测试的结构以及贡献说明

---

## 🧪 运行测试

提供 105 个基于模拟 Steam 库（`FakeLibrary`）环境编写的 xUnit 测试。

```powershell
dotnet test "ue4ss tool.slnx"
```

```text
통과!  - 실패: 0, 통과: 105, 건너뜀: 0, 전체: 105, 기간: ~450 ms - Ue4ssTool.Tests.dll (net10.0)
```

---

## 🔒 安全保障

* **只读扫描**：扫描过程中绝不修改或运行任何游戏文件。
* **用户事先批准**：在写入／删除文件之前，会在确认窗口中显示受影响的文件列表，只有在获得批准后才会执行。
* **保留在回收站**：移除模组加载器时不会永久删除，而是安全地移动到 Windows 回收站。
* **无需管理员权限**：以普通用户权限即可完成所有 Steam 库操作。

