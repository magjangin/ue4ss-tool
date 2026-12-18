[한국어](../docs/ue4ss-lifecycle.md) · [English](../docs-en/ue4ss-lifecycle.md) · [日本語](../docs-ja/ue4ss-lifecycle.md) · [简体中文](ue4ss-lifecycle.md)

> 本文档为韩语原版的翻译。

# UE4SS 生命周期管理 (UE4SS Lifecycle)

`ue4ss tool` 安全地管理模组加载器的整个生命周期，涵盖发行版下载、安装、配置文件修补、更新、禁用与安全移除。

---

## 1. 发行版查找与下载缓存 (`Ue4ssReleases`)

* **对接 GitHub REST API**:
  * 从官方 RE-UE4SS 仓库（`https://api.github.com/repos/UE4SS-RE/RE-UE4SS/releases`）查询最新稳定版和实验版标签。
  * 设计上即使处于网络故障或离线状态，也能直接使用此前已下载过的安装包。
* **本地缓存路径**:
  ```
  %LOCALAPPDATA%\ue4ss tool\packages\
  ```
  已下载的 zip 文件会直接复用本地缓存，避免重复下载。

### 支持引擎矩阵

| 引擎版本 | 稳定版 (v3.0.1) | 最新实验版 (experimental-latest) | 推荐选择 |
|---|:---:|:---:|:---:|
| **UE 4.7 ~ 4.10** | ✗ | **✓** | 实验版 |
| **UE 4.11 ~ 5.3** | **✓** | **✓** | 实验版或稳定版 |
| **UE 5.4 ~ 5.8** | ✗ | **✓** | 实验版 |
| **开发/测试构建 (Non-Shipping)** | ✗ | **✓** | 实验版 |

---

## 2. 安装包布局 (Layouts)

根据 UE4SS 发行版的不同，压缩包内部与安装目录中的结构也不同：

```
[最新实验版 - Subfolder 布局]
<GameExeDir>/
  ├── <Game>-Win64-Shipping.exe
  ├── dwmapi.dll                     # 注入代理 DLL
  └── ue4ss/
      ├── UE4SS.dll                  # 核心引擎
      ├── UE4SS-settings.ini         # 设置文件
      └── Mods/                      # 模组目录
          ├── mods.txt
          └── ...

[旧稳定版 - Flat 布局]
<GameExeDir>/
  ├── <Game>-Win64-Shipping.exe
  ├── dwmapi.dll                     # 注入代理 DLL
  ├── UE4SS.dll                      # 位于 exe 旁
  ├── UE4SS-settings.ini             # 位于 exe 旁
  └── Mods/                          # 位于 exe 旁
```

---

## 3. 安装预检 (`Preflight`)

在执行安装前，[Ue4ssInstaller.Preflight](file:///h:/source/repos/ue4ss%20tool/ue4ss%20tool/Ue4ssInstaller.cs) 会检查冲突，防止破坏现有游戏文件或设置。一旦发现冲突即抛出 `InstallBlockedException` 并中止操作：

1. **游戏运行状态检查**:
   * 若游戏 exe 正在运行，替换 DLL 会引发 `Access Denied`，因此会立即拦截。
2. **防止布局混杂**:
   * 若向已安装 Flat 布局的位置安装 Subfolder 安装包（或反之），两种布局混杂会导致崩溃，因此会阻止安装并引导先移除旧安装。
3. **保护其他模组的代理 DLL**:
   * 若文件夹中已存在 `dwmapi.dll`，但其产品名称不是 `UE4SS Injection Proxy`（例如 ReShade 或其他第三方包装器），则阻止安装以免覆盖重要的外部文件。
4. **防止路径穿越 (Path Traversal)**:
   * 检查 zip 压缩包内的相对路径是否包含逃逸出安装目录上层（`..`）的恶意路径。

---

## 4. 调试与 GUI 控制台自动修补 (`Ue4ssSettings`)

RE-UE4SS 的默认发行包关闭了控制台窗口，难以确认模组加载状态。工具在安装和更新时会通过 [Ue4ssSettings.cs](file:///h:/source/repos/ue4ss%20tool/ue4ss%20tool/Ue4ssSettings.cs) 自动启用相关设置。

* **目标键 (`ConsoleKeys`)**:
  ```ini
  [Debug]
  ConsoleEnabled = 1
  GuiConsoleEnabled = 1
  GuiConsoleVisible = 1
  ```
* **非破坏性解析 (Non-destructive patching)**:
  * 自动检测并保留 UTF-8 BOM 是否存在。
  * 原样保留现有换行符（`\r\n` 或 `\n`）。
  * 绝不修改注释（`;`、`#`）或其他配置项，仅将上述 3 个键替换为 `1`。
  * 若不存在 `[Debug]` 节或对应键，则自动插入该节及键。

---

## 5. 更新与模组保留机制

在更新到新版 UE4SS 时，保护用户自行制作或添加的模组不被清空：
* **保留目标文件 (`UserFiles`)**:
  * `UE4SS-settings.ini`（但 3 项控制台启用设置会自动修正为 `1`）
  * `Mods/mods.txt`
  * `Mods/mods.json`
  * 未包含在原版压缩包中的用户**自定义模组子文件夹**
* 如果用户在确认窗口（`ConfirmDialog`）中取消勾选 **`기존 설정 파일 및 모드 목록 유지`（保留现有设置文件与模组列表）**，也可重置为原版默认文件。

---

## 6. 禁用（关闭/开启）

当希望以原版状态启动游戏时，无需彻底删除模组，即可一键停止注入：
* **关闭 (Disable)**:
  将 `dwmapi.dll` ➔ 重命名为 `dwmapi.dll.disabled`。
  Windows 加载器不再加载代理 DLL，从而以原版状态运行游戏。
* **开启 (Enable)**:
  将 `dwmapi.dll.disabled` ➔ 还原为 `dwmapi.dll`。

---

## 7. 安全移除（移至回收站）

[Ue4ssInstaller.Uninstall](file:///h:/source/repos/ue4ss%20tool/ue4ss%20tool/Ue4ssInstaller.cs) 不会使用 `File.Delete` 永久删除文件，而是将其移入 **Windows 回收站（Recycle Bin）**：

* **Subfolder 布局**:
  * 仅将 `dwmapi.dll` 和 `ue4ss\` 文件夹移至回收站。
* **Flat 布局**:
  * 由于与游戏文件共存于同一目录，因此执行严格的白名单检查：
    * 确定项：`UE4SS.dll`、`UE4SS.pdb`、`UE4SS-settings.ini`、`UE4SS.log`、`Mods/`、`UE4SS_Signatures`、`MemberVariableLayout.ini`、`VTableLayout.ini`、`UE4SS_ObjectDump.txt`
    * 条件项（`MarkedFlatItems`）：`README.md`、`Changelog.md`、`API.txt`、`LICENSE` 等**仅当文件开头部分包含 `"UE4SS"` 一词时**才予移除。
* 绝不会触碰运行游戏所需的本体二进制文件及引擎资源。
