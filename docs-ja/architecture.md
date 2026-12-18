[한국어](../docs/architecture.md) · [English](../docs-en/architecture.md) · [日本語](architecture.md) · [简体中文](../docs-zh-CN/architecture.md)

> このドキュメントは韓国語版の翻訳です。

# システムアーキテクチャ (Architecture)

`ue4ss tool` は、Avalonia UI ベースのプレゼンテーション層とドメインロジック（Steam 検出、Unreal 解析、UE4SS ライフサイクル）が明確に分離された構造で設計されています。

---

## 1. アーキテクチャ階層構造

```mermaid
graph TD
    subgraph UI_Layer [プレゼンテーション層]
        MW[MainWindow.axaml / .cs]
        CD[ConfirmDialog.cs]
        CV[Converters.cs]
    end

    subgraph Service_Layer [オーケストレーション層]
        US[UnrealScanner]
        UG[UnrealGame]
    end

    subgraph Domain_Layer [エンジン & Steam 検出層]
        UI[UnrealInspector]
        SL[SteamLibraries]
        SC[SteamCatalog]
    end

    subgraph Lifecycle_Layer [UE4SS ライフサイクル層]
        UR[Ue4ssReleases]
        UIn[Ue4ssInstaller]
        USt[Ue4ssState]
        USet[Ue4ssSettings]
    end

    MW --> US
    MW --> UR
    MW --> UIn
    MW --> CD
    US --> SL
    US --> SC
    US --> UI
    US --> USt
    UIn --> USt
    UIn --> USet
```

---

## 2. 主要データパイプライン

### ① スキャンパイプライン (Scan Pipeline)

ユーザーが **`스캔 시작`（スキャン開始）** を押すと、バックグラウンドタスク（`Task.Run`）でスキャンが進行します：

```mermaid
sequenceDiagram
    autonumber
    actor User as ユーザー
    participant UI as MainWindow
    participant Scanner as UnrealScanner
    participant Steam as SteamLibraries / SteamCatalog
    participant Inspector as UnrealInspector
    participant State as Ue4ssState

    User->>UI: 「스캔 시작」(スキャン開始) クリック
    UI->>Scanner: Scan(customRoots, onProgress)
    Scanner->>Steam: FindCommonFolders()
    Note over Steam: レジストリ、libraryfolders.vdf、<br/>ルート保存コピーを探索
    Scanner->>Steam: LoadAllNames() (.acf パース)
    
    loop 各ゲームフォルダを並列探索
        Scanner->>Inspector: Inspect(gameDir)
        Note over Inspector: Binaries/Content 検査<br/>Shipping exe 選定<br/>エンジンバージョン/アンチチート判別
        Scanner->>State: Inspect(exeDir)
        Note over State: dwmapi.dll およびレイアウト検査
    end
    
    Scanner-->>UI: ScanResult 返却
    UI->>UI: ApplyFilter() およびゲーム一覧更新
```

### ② インストールおよびアップデートパイプライン (Install & Update Pipeline)

```mermaid
sequenceDiagram
    autonumber
    actor User as ユーザー
    participant UI as MainWindow
    participant Releases as Ue4ssReleases
    participant Installer as Ue4ssInstaller
    participant Dialog as ConfirmDialog
    participant Settings as Ue4ssSettings

    User->>UI: パッケージ選択後「インストール/アップデート」クリック
    UI->>Releases: EnsureDownloadedAsync(pkg)
    Note over Releases: GitHub からダウンロードまたは<br/>%LOCALAPPDATA% キャッシュ返却
    UI->>Installer: Preflight(zipPath, exeDir)
    Note over Installer: ファイル競合・実行有無の事前検証
    UI->>Dialog: ConfirmInstallAsync(report)
    Dialog-->>User: 書き込むファイル / 保持するファイル確認ウィンドウ表示
    User->>Dialog: 「インストール実行」承認
    Dialog-->>UI: 承認 (true)
    UI->>Installer: Install(zipPath, exeDir, preserveUserFiles)
    Note over Installer: zip 展開 + 既存 MOD ファイル保持
    Installer->>Settings: ForceConsoleOn(iniPath)
    Note over Settings: ConsoleEnabled, GuiConsoleEnabled,<br/>GuiConsoleVisible = 1 注入
    UI->>UI: 状態更新および完了通知
```

---

## 3. コアモジュール別の責務とインターフェース

### 1) プレゼンテーション層
* **`MainWindow.axaml / .cs`**:
  * 非同期スキャンのトリガーおよびステータスバー（進捗率、総ゲーム数、エンジン別統計）のレンダリング。
  * `FilterCombo`（UE5、UE4、UE3、インストール済み、未インストール、アンチチートなど）によるクライアントサイドフィルタリング。
  * アクションボタン：インストール／アップデート、無効化トグル、安全削除、ショートカット（Mods フォルダを開く、ini を開く、ログを開く）。
* **`ConfirmDialog.cs`**:
  * ランタイムにコードで生成される Avalonia モーダルウィンドウ。インストール／アップデート／削除時に影響を受けるファイル一覧を事前に提示し、ユーザーの確認を受けます。
* **`Converters.cs`**:
  * `Ue4ssSupportConverter`：対応可否に応じて UI バッジスタイル（緑／黄／赤）をマッピング。

### 2) ドメインおよび Steam 層
* **`SteamLibraries.cs`**:
  * レジストリ（`HKCU\Software\Valve\Steam`、`HKLM\SOFTWARE\WOW6432Node\Valve\Steam`）から基本パスを取得。
  * すべてのライブラリの `libraryfolders.vdf` をパースし、追加ドライブのライブラリと `steamapps\common` フォルダを収集。
  * `FindPreservedGameFolders()`：ドライブルート（例：`D:\GameName`）に別途バックアップされた非 Steam Unreal 保存コピーフォルダを自動検出。
* **`SteamCatalog.cs`**:
  * `steamapps\appmanifest_<appid>.acf` の `installdir` と `name` をマッピングし、フォルダ名の代わりに公式ストアのゲームタイトルを表示。
* **`UnrealInspector.cs`**:
  * フォルダを読み取り専用で検査し、Unreal プロジェクト構造、実際の Shipping exe、エンジン世代／バージョン、アンチチートを判定。

### 3) UE4SS 管理層
* **`Ue4ssState.cs`**:
  * ゲーム exe フォルダに UE4SS がインストールされているか検出（`dwmapi.dll` バージョンリソースの製品名が `UE4SS Injection Proxy` であるか確認）。
  * レイアウト判別（`Subfolder`、`Flat`、`LegacyXinput`）。
  * `.disabled` 拡張子の有無により有効／無効状態を返却。
* **`Ue4ssReleases.cs`**:
  * RE-UE4SS GitHub API（`api.github.com/repos/UE4SS-RE/RE-UE4SS/releases`）を呼び出し。
  * 安定版（v3.0.1）および実験版（`experimental-latest`）一覧を取得し、ダウンロードキャッシュを管理。
* **`Ue4ssInstaller.cs`**:
  * zip 配置を解析し、対象フォルダへ安全に展開。
  * ゲームプロセスの実行有無を検査（`Process.GetProcessesByName`）。
  * 削除時は `Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile/DeleteDirectory` を用いて **Windows ごみ箱** へ安全に移動。
* **`Ue4ssSettings.cs`**:
  * `UE4SS-settings.ini` の `[Debug]` セクションを解析し、デバッグおよび GUI コンソールウィンドウ設定を強制的に `1` で有効化。

## コード監査記録 (2026-11-23)

全ソース（約 2,000 行）とテスト 94 件を点検した結果と対応：

* **リファクタリング適用**
  * `Ue4ssSettings`：`ForceConsoleOn/Off(path)` が BOM 処理・読み込み・書き込みを重複実装していた箇所を `Rewrite` ヘルパーへ統合（動作同一）。
  * `MainWindow`：インストール／削除／トグルに 3 箇所コピペされていた「ゲーム実行中」ガードを `IsGameRunningAsync` に、`Open`/`OpenText` を `Launch` に統合。
* **ボトルネック改善**
  * `Ue4ssReleases.FetchAsync`：実験版・安定版 GitHub リリースリクエストを順次 → `Task.WhenAll` 同時リクエストへ変更（順序維持）。一覧読み込みの待ち時間が約半分に短縮。
* **点検したが維持したもの**
  * `UnrealInspector.ScanBranchString`：4 MiB チャンク + 64 バイトオーバーラップ構造は妥当であり、バージョンリソースで解決できない場合のみ呼ばれるためそのまま維持。
  * `UnrealScanner`：フォルダごとの `Parallel.ForEach` で既に並列化済み。
  * `Ue4ssSettings` の On/Off テキストパッチループはキー欠落時の挿入有無が異なるため（On は挿入、Off はしない）、無理に統合しなかった。
* **検証**：`dotnet test` 94 件通過、Release ビルド警告 0。インゲーム（GUI 実機）再検証は未実施。
