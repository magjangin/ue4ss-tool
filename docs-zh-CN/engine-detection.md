[한국어](../docs/engine-detection.md) · [English](../docs-en/engine-detection.md) · [日本語](../docs-ja/engine-detection.md) · [简体中文](engine-detection.md)

> 本文档为韩语原版的翻译。

# Unreal Engine 判别算法 (Engine Detection)

`ue4ss tool` 的 [UnrealInspector.cs](file:///h:/source/repos/ue4ss%20tool/ue4ss%20tool/UnrealInspector.cs) 以只读方式检查游戏文件夹，精确推导是否使用 Unreal Engine、实际可执行二进制文件、引擎代际及具体版本、反作弊等信息。

---

## 1. 项目文件夹搜索 (`FindProjects`)

在常见 Steam 游戏安装根目录下，游戏可执行文件往往并不在根目录，而是被多层子文件夹包裹。

* **最大搜索深度 (`MaxProjectDepth = 3`)**:
  * 使用广度优先搜索（BFS）队列，从安装根目录向下最多搜索 3 层子文件夹。
* **跳过列表 (`SkipDirs`)**:
  * 为提高扫描性能并减少不必要的 I/O，以下目录不会加入搜索队列：
    `Engine`、`_CommonRedist`、`__Installer`、`DirectX`、`EasyAntiCheat`、`BattlEye`、`ue4ss`、`Mods`、`Saved`、`.git` 等。

### 项目判定标准 (`AsProject`)
必须同时满足以下所有条件，才会被判定为有效的 UE4/UE5 项目：
1. 该目录下同时存在 `Binaries` 和 `Content` 文件夹。
2. 检查 Unreal 打包痕迹：
   * 存在 `Content\Paks` 文件夹，或者
   * 项目目录紧邻（父目录）中存在 `Engine` 文件夹（支持 Loose 文件构建）。
3. `Binaries\<Platform>`（按 `Win64`、`WinGDK`、`Win32` 顺序）文件夹内存在有效可执行文件。

---

## 2. 选定真实游戏可执行文件 (`PickGameExe`)

`Binaries\Win64` 文件夹中同时存在崩溃报告器、安装辅助程序、Web 进程等多种 exe。工具按照精细的优先级规则选定真实的游戏 exe。

### ① 排除辅助可执行文件 (`HelperExe` Regex)
匹配以下模式的文件会从候选中排除：
```regex
^(CrashReportClient|UnrealCEFSubProcess|EpicWebHelper|UE4PrereqSetup.*|UEPrereqSetup.*|start_protected_game|EasyAntiCheat.*|BEService.*|.*_BE|.*Setup.*|.*Installer.*|.*Uninst.*|UE3ShaderCompileWorker|ShaderCompileWorker|curl|7za?)\.exe$
```

### ② 可执行文件优先级
1. **Shipping exe (`*-Win64-Shipping.exe`)**:
   * 优先选择以项目名称开头的文件（如 `MyGame-Win64-Shipping.exe`）。
   * 若项目文件夹名与 exe 名称不同（如文件夹名 `Platform8` ➔ 文件名 `Exit8-Win64-Shipping.exe`），则选择体积最大的 Shipping exe。
2. **`<项目名>.exe`**:
   * 不带 Shipping 后缀的独立构建文件。
3. **文件体积最大的 exe**:
   * 若以上规则均未命中，则将体积最大的二进制文件视为游戏本体。

---

## 3. 引擎代际与版本判别 (`ReadEngineVersion`)

引擎版本是决定 UE4SS 兼容性的最核心依据，采用两阶段判别策略。

```mermaid
flowchart TD
    Start[开始分析真实游戏 exe] --> Step1[第 1 阶段: 检查 FileVersionInfo]
    Step1 --> CheckResource{FILEVERSION 资源是否处于<br/>UE 引擎版本范围内?}
    CheckResource -- 是 (4.0~4.27 或 5.0~5.20) --> SuccessResource[版本确定<br/>来源: exe 版本信息]
    CheckResource -- 否 (已被替换为游戏自有版本) --> Step2[第 2 阶段: 二进制字节流扫描]
    Step2 --> ScanBytes[4MB 分块 + 64B 重叠流式扫描]
    ScanBytes --> CheckNeedle{发现 '+UE5+Release-' 或<br/>'+UE4+Release-'?}
    CheckNeedle -- 发现 --> SuccessStream[版本确定<br/>来源: exe 内的引擎分支字符串]
    CheckNeedle -- 未发现 --> Fail[版本未知<br/>UnrealGeneration.Unknown]
```

### 第 1 阶段：检查 Windows 文件版本资源
Unreal Engine 在默认构建时会将引擎版本（如 `5.3.2.0`）写入可执行文件的 `FILEVERSION`。
* **合理性校验 (`EngineVersion.IsPlausible`)**:
  * Major 为 4 时：Minor 必须在 `0` ～ `27` 之间才有效。
  * Major 为 5 时：Minor 必须在 `0` ～ `20` 之间才有效。
  * 若游戏开发商将文件版本改成了 `1.0.8767` 这类自有构建号，则无法通过本阶段，进入第 2 阶段。

### 第 2 阶段：二进制分支字符串扫描 (`ScanBranchString`)
Unreal Engine 在构建时会将引擎发布分支字符串嵌入二进制文件中（UE 4.2x 起）。
* **字节签名 (Needles)**:
  * UTF-16 与 ASCII 编码：`+UE5+Release-`、`+UE4+Release-`
* **分块流式读取**:
  * 为避免浪费内存，使用 `4MB` 缓冲区顺序读取。
  * 为防止字符串刚好被分块边界截断导致漏检，采用 **64 字节重叠（Overlap）**，将上一分块末尾复制到下一分块开头。
* **版本提取正则表达式**:
  ```regex
  \+UE([45])\+Release-(\d)\.(\d{1,2})
  ```
  校验提取出的版本（如 `5.2`）的合理性后最终确定版本。

---

## 4. Unreal Engine 3 (UE3) 历史版本判别 (`FindUe3`)

虽然 UE3 不受 UE4SS 支持，但工具仍会进行检测并在 UI 中显示，以便用户明确了解游戏类型。
* **UE3 目录特征**:
  * 存在 `Binaries\Win64` 或 `Binaries\Win32` 文件夹。
  * 目录内存在 `<GameName>Game\Cooked*`（如 `CookedPC`、`CookedPCConsole`）结构。

---

## 5. 附加特性检测

* **IoStore 检测 (`UsesIoStore`)**:
  * 检查 `Content\Paks` 中是否存在 `*.utoc` 文件，用于标识是否采用 UE5 新一代容器打包格式（IoStore）。
* **反作弊检测 (`DetectAntiCheat`)**:
  * 在安装根目录或 exe 目录中检查以下特征并以位标志记录：
    * **EasyAntiCheat**：`EasyAntiCheat` 文件夹或 `start_protected_game.exe`
    * **BattlEye**：`BattlEye` 文件夹或 `*_BE.exe`
  * 向启用了反作弊的在线游戏注入 DLL 存在封号风险，因此会在 UI 中显示警告徽章。
