[한국어](../docs/engine-detection.md) · [English](../docs-en/engine-detection.md) · [日本語](engine-detection.md) · [简体中文](../docs-zh-CN/engine-detection.md)

> このドキュメントは韓国語版の翻訳です。

# Unreal Engine 判別アルゴリズム (Engine Detection)

`ue4ss tool` の [UnrealInspector.cs](file:///h:/source/repos/ue4ss%20tool/ue4ss%20tool/UnrealInspector.cs) は、ゲームフォルダを読み取り専用で検査し、Unreal Engine の使用有無、実際の実行バイナリ、エンジン世代および詳細バージョン、アンチチートなどを精密に導き出します。

---

## 1. プロジェクトフォルダ探索 (`FindProjects`)

一般的な Steam ゲームのインストールルートには、ゲーム実行ファイルが直下に存在しなかったり、サブフォルダに複数階層包まれていたりすることが多くあります。

* **最大探索深度 (`MaxProjectDepth = 3`)**:
  * 幅優先探索（BFS）キューを用いて、インストールルートから最大 3 階層下までサブフォルダを探索します。
* **スキップ一覧 (`SkipDirs`)**:
  * 探索性能向上と不要な I/O 削減のため、次のフォルダは探索キューに入れません：
    `Engine`, `_CommonRedist`, `__Installer`, `DirectX`, `EasyAntiCheat`, `BattlEye`, `ue4ss`, `Mods`, `Saved`, `.git` など。

### プロジェクト判定基準 (`AsProject`)
次の条件をすべて満たして初めて有効な UE4/UE5 プロジェクトと判定します：
1. 該当フォルダ配下に `Binaries` と `Content` フォルダが同時に存在すること。
2. Unreal パッケージングの痕跡を確認：
   * `Content\Paks` フォルダが存在する、または
   * プロジェクトフォルダのすぐ隣（親ディレクトリ）に `Engine` フォルダが存在すること（Loose ファイルビルド対応）。
3. `Binaries\<Platform>`（`Win64`、`WinGDK`、`Win32` の順）フォルダ内に有効な実行ファイルが存在すること。

---

## 2. 実際のゲーム実行ファイルの選定 (`PickGameExe`)

`Binaries\Win64` フォルダ内にはクラッシュレポーターやセットアップヘルパー、Web プロセスなど多様な exe が共存します。ツールは精緻な優先順位ルールに従って実際のゲーム exe を選定します。

### ① ヘルパー実行ファイルの除外 (`HelperExe` Regex)
次のパターンに一致するファイルは候補から除外します：
```regex
^(CrashReportClient|UnrealCEFSubProcess|EpicWebHelper|UE4PrereqSetup.*|UEPrereqSetup.*|start_protected_game|EasyAntiCheat.*|BEService.*|.*_BE|.*Setup.*|.*Installer.*|.*Uninst.*|UE3ShaderCompileWorker|ShaderCompileWorker|curl|7za?)\.exe$
```

### ② 実行ファイルの優先順位
1. **Shipping exe (`*-Win64-Shipping.exe`)**:
   * プロジェクト名で始まるファイルを優先（例：`MyGame-Win64-Shipping.exe`）。
   * プロジェクトフォルダ名と exe 名が異なる場合（例：フォルダ名 `Platform8` ➔ ファイル名 `Exit8-Win64-Shipping.exe`）、最も容量の大きい Shipping exe を選択。
2. **`<プロジェクト名>.exe`**:
   * Shipping 接尾辞のない独立ビルドファイル。
3. **最もファイルサイズが大きい exe**:
   * 上記ルールに該当しない場合、最も容量の大きいバイナリをゲーム本体とみなします。

---

## 3. エンジン世代およびバージョン判別 (`ReadEngineVersion`)

エンジンバージョンは UE4SS の互換性を決定づける最も重要な基準です。2 段階の判別戦略を使用します。

```mermaid
flowchart TD
    Start[実際のゲーム exe 解析開始] --> Step1[第1段階: FileVersionInfo 検査]
    Step1 --> CheckResource{FILEVERSION リソースが<br/>UE エンジンバージョン範囲内か?}
    CheckResource -- はい (4.0~4.27 または 5.0~5.20) --> SuccessResource[バージョン確定<br/>出典: exe バージョン情報]
    CheckResource -- いいえ (ゲーム独自バージョンに変更) --> Step2[第2段階: バイナリバイトストリームスキャン]
    Step2 --> ScanBytes[4MB チャンク + 64B オーバーラップストリームスキャン]
    ScanBytes --> CheckNeedle{'+UE5+Release-' または<br/>'+UE4+Release-' を発見?}
    CheckNeedle -- 発見 --> SuccessStream[バージョン確定<br/>出典: exe 内のエンジンブランチ文字列]
    CheckNeedle -- 未発見 --> Fail[バージョン不明<br/>UnrealGeneration.Unknown]
```

### 第1段階: Windows ファイルバージョンリソース検査
Unreal Engine はデフォルトビルド時に実行ファイルの `FILEVERSION` にエンジンバージョン（例：`5.3.2.0`）を記録します。
* **妥当性検査 (`EngineVersion.IsPlausible`)**:
  * Major が 4 の場合：Minor が `0` 〜 `27` の間であれば有効。
  * Major が 5 の場合：Minor が `0` 〜 `20` の間であれば有効。
  * ゲーム開発元がファイルバージョンを `1.0.8767` のように独自ビルドバージョンへ変更している場合、この段階を通過せず第2段階へ進みます。

### 第2段階: バイナリブランチ文字列スキャン (`ScanBranchString`)
Unreal Engine バイナリ内部にはビルド時にエンジンリリースブランチ文字列が埋め込まれます（UE 4.2x 以降）。
* **バイトシグネチャ (Needles)**:
  * UTF-16 および ASCII エンコーディング：`+UE5+Release-`、`+UE4+Release-`
* **チャンクストリーミング方式**:
  * メモリ浪費を防ぐため `4MB` 単位のバッファで順次読み込みを行います。
  * チャンク境界で文字列が分断されて検索漏れになるのを防ぐため、**64 バイトオーバーラップ（Overlap）** を適用し、前のチャンク末尾を次のチャンク先頭にコピーします。
* **バージョン抽出正規表現**:
  ```regex
  \+UE([45])\+Release-(\d)\.(\d{1,2})
  ```
  抽出されたバージョン（例：`5.2`）の妥当性を検証してバージョンを確定します。

---

## 4. Unreal Engine 3 (UE3) レガシー判別 (`FindUe3`)

UE3 は UE4SS のサポート対象外ですが、ユーザーがゲーム種別を明確に把握できるよう検出して UI に表示します。
* **UE3 ディレクトリ特徴**:
  * `Binaries\Win64` または `Binaries\Win32` フォルダの存在。
  * フォルダ内に `<GameName>Game\Cooked*`（例：`CookedPC`、`CookedPCConsole`）構造が存在。

---

## 5. 付加特性の検出

* **IoStore 検出 (`UsesIoStore`)**:
  * `Content\Paks` 内に `*.utoc` ファイルが存在するか確認し、UE5 の次世代コンテナパッケージング（IoStore）使用有無を表示します。
* **アンチチート検出 (`DetectAntiCheat`)**:
  * インストールルートまたは exe フォルダで次を確認しビットフラグで検出します：
    * **EasyAntiCheat**: `EasyAntiCheat` フォルダまたは `start_protected_game.exe`
    * **BattlEye**: `BattlEye` フォルダまたは `*_BE.exe`
  * アンチチートが有効なオンラインゲームへ DLL を注入すると制裁リスクがあるため、UI で警告バッジを表示します。
