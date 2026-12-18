[한국어](../docs/ue4ss-lifecycle.md) · [English](../docs-en/ue4ss-lifecycle.md) · [日本語](ue4ss-lifecycle.md) · [简体中文](../docs-zh-CN/ue4ss-lifecycle.md)

> このドキュメントは韓国語版の翻訳です。

# UE4SS ライフサイクル管理 (UE4SS Lifecycle)

`ue4ss tool` は、MOD ローダーのリリースダウンロードからインストール、設定ファイルパッチ、アップデート、無効化、安全削除までライフサイクル（Lifecycle）全体を安全に管理します。

---

## 1. リリース探索とダウンロードキャッシュ (`Ue4ssReleases`)

* **GitHub REST API 連携**:
  * 公式 RE-UE4SS リポジトリ（`https://api.github.com/repos/UE4SS-RE/RE-UE4SS/releases`）から最新の安定版・実験版タグを照会します。
  * ネットワーク障害やオフライン状態でも、すでに取得済みのパッケージを即座に使えるよう設計されています。
* **ローカルキャッシュパス**:
  ```
  %LOCALAPPDATA%\ue4ss tool\packages\
  ```
  すでにダウンロード済みの zip ファイルは再取得せずローカルキャッシュを再利用します。

### 対応エンジン別パッケージマトリックス

| エンジンバージョン | 安定版 (v3.0.1) | 最新実験版 (experimental-latest) | 推奨選択 |
|---|:---:|:---:|:---:|
| **UE 4.7 ~ 4.10** | ✗ | **✓** | 実験版 |
| **UE 4.11 ~ 5.3** | **✓** | **✓** | 実験版または安定版 |
| **UE 5.4 ~ 5.8** | ✗ | **✓** | 実験版 |
| **開発/テストビルド (Non-Shipping)** | ✗ | **✓** | 実験版 |

---

## 2. パッケージレイアウト (Layouts)

UE4SS のリリースバージョンに応じて、圧縮ファイル内部およびインストールフォルダ内の構造が異なります：

```
[最新実験版 - Subfolder レイアウト]
<GameExeDir>/
  ├── <Game>-Win64-Shipping.exe
  ├── dwmapi.dll                     # 注入プロキシ DLL
  └── ue4ss/
      ├── UE4SS.dll                  # コアエンジン
      ├── UE4SS-settings.ini         # 設定ファイル
      └── Mods/                      # MOD ディレクトリ
          ├── mods.txt
          └── ...

[旧安定版 - Flat レイアウト]
<GameExeDir>/
  ├── <Game>-Win64-Shipping.exe
  ├── dwmapi.dll                     # 注入プロキシ DLL
  ├── UE4SS.dll                      # exe 横に共存
  ├── UE4SS-settings.ini             # exe 横に共存
  └── Mods/                          # exe 横に共存
```

---

## 3. インストール事前検証 (`Preflight`)

インストールを進める前に、既存のゲームファイルや設定が壊れないよう [Ue4ssInstaller.Preflight](file:///h:/source/repos/ue4ss%20tool/ue4ss%20tool/Ue4ssInstaller.cs) で競合を検査します。競合が検出されると `InstallBlockedException` をスローして処理を中断します：

1. **ゲーム実行有無の検査**:
   * ゲーム exe が実行中だと DLL 置換時に `Access Denied` が発生するため即座にブロックします。
2. **配置混在の防止**:
   * すでに Flat レイアウトでインストールされた箇所へ Subfolder パッケージを入れたり、その逆を行ったりすると 2 つの配置が混ざってクラッシュするためインストールを止め、既存インストールの削除を促します。
3. **他 MOD プロキシ DLL の保護**:
   * フォルダにすでに `dwmapi.dll` が存在するものの製品名が `UE4SS Injection Proxy` ではない場合（例：ReShade、その他サードパーティラッパー）、重要な外部ファイルを上書きしないようブロックします。
4. **Path Traversal 防止**:
   * zip 圧縮ファイルの相対パスがインストールフォルダ上位（`..`）へ脱出する悪意あるパスでないか検査します。

---

## 4. デバッグおよび GUI コンソールの自動パッチ (`Ue4ssSettings`)

RE-UE4SS のデフォルトリリースパッケージはコンソールウィンドウがオフになっており、MOD の読み込み状態を確認しづらいです。ツールはインストールおよびアップデート時に [Ue4ssSettings.cs](file:///h:/source/repos/ue4ss%20tool/ue4ss%20tool/Ue4ssSettings.cs) を通じて設定を自動で有効化します。

* **ターゲットキー (`ConsoleKeys`)**:
  ```ini
  [Debug]
  ConsoleEnabled = 1
  GuiConsoleEnabled = 1
  GuiConsoleVisible = 1
  ```
* **非破壊パース (Non-destructive patching)**:
  * UTF-8 BOM の有無を自動検出して保持します。
  * 既存の改行コード（`\r\n` または `\n`）をそのまま維持します。
  * コメント（`;`、`#`）や他の設定値には一切触れず、上記 3 つのキーのみを `1` に置換します。
  * `[Debug]` セクションや該当キーがなければ自動でセクションおよびキーを挿入します。

---

## 5. アップデートおよび MOD 保持メカニズム

新バージョンの UE4SS へアップデートする際、ユーザーが自ら作成・追加した MOD が消えてしまわないよう保護します：
* **保持対象ファイル (`UserFiles`)**:
  * `UE4SS-settings.ini`（ただしコンソール有効化 3 設定は `1` へ自動補正）
  * `Mods/mods.txt`
  * `Mods/mods.json`
  * パッケージ純正に含まれないユーザーの **カスタム MOD サブフォルダ**
* 確認ウィンドウ（`ConfirmDialog`）で **`기존 설정 파일 및 모드 목록 유지`（既存の設定ファイルと MOD 一覧を保持）** チェックボックスを外せば純正の初期ファイルへ初期化することも可能です。

---

## 6. 無効化 (オフ/オン)

ゲームをバニラ状態で起動したいとき、MOD を完全に削除しなくてもワンクリックで注入を止められます：
* **オフ (Disable)**:
  `dwmapi.dll` ➔ `dwmapi.dll.disabled` へリネーム。
  Windows ローダーはプロキシ DLL を読み込まなくなるためバニラ状態で起動します。
* **オン (Enable)**:
  `dwmapi.dll.disabled` ➔ `dwmapi.dll` へ復元。

---

## 7. 安全削除 (ごみ箱へ移動)

[Ue4ssInstaller.Uninstall](file:///h:/source/repos/ue4ss%20tool/ue4ss%20tool/Ue4ssInstaller.cs) は `File.Delete` で完全削除するのではなく、**Windows のごみ箱（Recycle Bin）** へ項目を送ります：

* **Subfolder レイアウト**:
  * `dwmapi.dll` と `ue4ss\` フォルダのみをごみ箱へ移動。
* **Flat レイアウト**:
  * ゲームファイルと同一フォルダに共存するため厳格なホワイトリスト検査を適用します：
    * 確定項目：`UE4SS.dll`、`UE4SS.pdb`、`UE4SS-settings.ini`、`UE4SS.log`、`Mods/`、`UE4SS_Signatures`、`MemberVariableLayout.ini`、`VTableLayout.ini`、`UE4SS_ObjectDump.txt`
    * 条件付き項目（`MarkedFlatItems`）：`README.md`、`Changelog.md`、`API.txt`、`LICENSE` などは **ファイル内容の先頭部分に「UE4SS」という単語が含まれる場合のみ** 削除。
* ゲーム実行に必要な本体バイナリとエンジンアセットには一切触れません。
