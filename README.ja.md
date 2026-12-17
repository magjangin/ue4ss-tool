[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> この文書は韓国語 README の翻訳です。リンク先のドキュメントは韓国語で書かれています。

# 🎮 ue4ss tool

<div align="center">

<img src="ue4ss tool/Assets/icon.png" width="128" height="128" alt="ue4ss tool icon" />
<br/><br/>

![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![Avalonia UI](https://img.shields.io/badge/Avalonia%20UI-12.2.1-8B5CF6?logo=avalonia&logoColor=white)
![Platform](https://img.shields.io/badge/Platform-Windows-0078D6?logo=windows&logoColor=white)
![Version](https://img.shields.io/badge/Version-v0.1.4-0EA5E9)
![Tests](https://img.shields.io/badge/Tests-105%20passed-brightgreen?logo=xunit&logoColor=white)

**Steam にインストールされた Unreal Engine（UE4/UE5/UE3）のゲームを自動で見つけ出し、<br/>[RE-UE4SS](https://github.com/UE4SS-RE/RE-UE4SS) MOD ローダーをワンクリックでインストール・アップデート・管理する Windows デスクトップツール**

[sister project: [steam-game-tool](https://github.com/magjangin/steam-game-tool)（Unity Mono/IL2CPP 判別ツール兼 MelonLoader インストーラー）]

</div>

---

> [!IMPORTANT]
> **なぜこのツールが必要なのですか？**
>
> Unreal Engine のゲームでは、インストールフォルダ直下の `<ゲーム>.exe` は実際の本体ではなく、ランチャーにすぎません。実際のゲームエンジンとバイナリは、`<インストールフォルダ>\<プロジェクト>\Binaries\Win64\<プロジェクト>-Win64-Shipping.exe` のような深いサブパスにあります。
>
> UE4SS はプロキシ DLL（`dwmapi.dll`）方式で動作するため、必ず **実際のゲーム exe があるフォルダ** にインストールしなければ正常に読み込まれません。**`ue4ss tool` は数多くの Steam ライブラリから実際のゲームバイナリの場所を正確に見つけ出し、MOD ローダーを安全に構成します。**

---

## ✨ 主な機能

* ⚡ **超高速ライブラリスキャン**：Windows レジストリ、Steam の `libraryfolders.vdf`、ドライブ直下の保存コピーを探索し、数百本のゲームの中から Unreal Engine のゲームだけを 1〜2 秒以内に高速抽出します。
* 🎯 **精密なエンジンバージョン判別**：実行ファイルの `FILEVERSION` リソースと、バイナリ内の `++UE5+Release-` / `++UE4+Release-` ブランチ文字列（4MB ストリームチャンク + 64B オーバーラップ）を解析し、正確なエンジンバージョン（UE 4.0〜5.8）を判別します。
* 📦 **GitHub リリースとの自動連携**：[RE-UE4SS](https://github.com/UE4SS-RE/RE-UE4SS) の最新安定版（v3.0.1）と実験版（experimental-latest）を GitHub API で照会し、ワンクリックでのダウンロードとローカルキャッシュを行います。
* 🛠️ **デバッグ & GUI コンソール管理**：バニラのパッケージではデフォルト値 `0`（オフ）になっている `UE4SS-settings.ini` の `ConsoleEnabled`、`GuiConsoleEnabled`、`GuiConsoleVisible` の値を、インストール／アップデート時に自動で `1` に固定します。管理パネルからワンクリックで **「콘솔 끄기/켜기」（コンソールのオフ／オン）** をいつでも切り替えられます。
* 🛡️ **安全なインストール（Preflight Check）**：既存のインストールレイアウトとの競合防止、他の MOD の DLL の保護、ゲーム実行中のインストールのブロックを行います。
* 🔄 **スマートアップデート & MOD 資産の保持**：コアとなる MOD ローダーのファイルだけを最新化し、ユーザーが作成した MOD フォルダや `mods.txt`、`mods.json`、設定ファイルは安全に維持します。
* 📴 **ワンクリック無効化（オフ／オン）**：ファイルを削除せず、プロキシ DLL の名前を `dwmapi.dll` ↔ `dwmapi.dll.disabled` で切り替えて、すぐにバニラの状態に戻します。
* 🗑️ **ごみ箱（Recycle Bin）への安全な削除**：ゲーム本体のファイルには一切触れず、UE4SS 関連のファイルだけを選んで Windows のごみ箱に移動します（いつでも復元可能）。
* 🚨 **アンチチート警告バッジ**：EasyAntiCheat（EAC）や BattlEye が適用されているかを検出し、オンラインアカウントが制裁を受けるリスクを事前に警告します。

---

## 🚀 クイックスタート

### 必要環境
* **OS**：Windows 10 バージョン 1809 以降、または Windows 11（x64）
* **ランタイム／SDK**：[.NET 10 SDK](https://dotnet.microsoft.com/download)

### 実行方法

```powershell
# リポジトリをクローン
git clone https://github.com/magjangin/ue4ss-tool.git
cd ue4ss-tool

# アプリケーションを実行
dotnet run --project "ue4ss tool/ue4ss tool.csproj"
```

### 基本的な使い方
1. **「스캔 시작」（スキャン開始）** をクリック：すべての Steam ライブラリと外部の保存コピーをスキャンします。
2. **「보기 필터」（表示フィルター）** を選択：UE5 / UE4 / UE3 / UE4SS インストール済み / 未インストール / アンチチート別にゲームを絞り込みます。
3. **ゲームを選択**：右側のパネルで、エンジンバージョン、実際のゲーム exe の場所、IoStore の有無、UE4SS との互換性を確認します。
4. **UE4SS パッケージを選択してから「설치」（インストール）**：GitHub からパッケージを取得し、インストールされるファイルの確認ウィンドウを経てから安全にインストールします。
5. **管理**：すでにインストール済みのゲームは、**「업데이트」（アップデート）**、**「끄기/켜기」（オフ／オン）**、**「콘솔 끄기/켜기」（コンソールのオフ／オン）**、**「제거 (휴지통)」（削除（ごみ箱））**、**「설정 파일 / Mods 폴더 / 로그 열기」（設定ファイル／Mods フォルダ／ログを開く）** ボタンで簡単に管理できます。

---

## 📊 UE4SS バージョンのサポート範囲

RE-UE4SS 公式リリース基準：

| エンジンバージョン | 安定版 (v3.0.1) | 最新実験版 (experimental-latest) | 備考 |
|---|:---:|:---:|---|
| **UE3、UE 4.6 以前** | ✗ | ✗ | UE4SS 非対応（情報表示のみ） |
| **UE 4.7 ~ 4.10** | ✗ | **✓** | 実験版が必須 |
| **UE 4.11 ~ 5.3** | **✓** | **✓** | 安定版・実験版の両方に対応 |
| **UE 5.4 ~ 5.8** | ✗ | **✓** | 実験版が必須（最新 UE5 対応） |
| **開発／テストビルド** | ✗ | **✓** | Non-Shipping バイナリ |

> [!TIP]
> デフォルトの選択は、サポート範囲が最も広い **最新実験版** です。すでにインストール済みのゲームを選ぶと、インストールされている構成と一致するパッケージを自動で選択します。

---

## 📁 パッケージレイアウト

UE4SS のバージョンによって配置構成が異なり、ツールがこれを自動で区別して管理します。

| レイアウト | フォルダ構成 | 該当バージョン |
|---|---|---|
| **Subfolder（サブフォルダ）** | `dwmapi.dll` + `ue4ss\UE4SS.dll`、`ue4ss\UE4SS-settings.ini`、`ue4ss\Mods\` | 最新実験版 |
| **Flat（exe の隣）** | `dwmapi.dll`、`UE4SS.dll`、`UE4SS-settings.ini`、`Mods\` すべて exe の隣 | 旧安定版 v3.0.x |
| **Legacy** | `xinput1_3.dll` + `UE4SS.dll` | レガシー v2.x（検出のみ対応） |

---

## 📚 詳細ドキュメント（Documentation）

内部の詳しい動作原理や開発関連のドキュメントは **[`docs/`](docs/README.md)** で確認できます：

* **[概要と解決する課題](docs/overview.md)**：ランチャーバイナリ vs 実際の Shipping バイナリ、プロキシ注入の仕組み
* **[システムアーキテクチャ](docs/architecture.md)**：レイヤー構造とスキャン／インストールのデータフロー図（Mermaid ダイアグラム）
* **[Unreal Engine 判別アルゴリズム](docs/engine-detection.md)**：BFS によるプロジェクト探索、exe の優先順位、4MB ストリームのバイトスキャン
* **[UE4SS ライフサイクル管理](docs/ue4ss-lifecycle.md)**：事前の競合検証（Preflight）、設定の強制有効化、ごみ箱への削除
* **[開発・テストガイド](docs/development-guide.md)**：ビルド方法、105 個の xUnit 単体テストの構成、コントリビューションの案内

---

## 🧪 テストの実行

モックの Steam ライブラリ（`FakeLibrary`）環境をもとに作成した 105 個の xUnit テストを用意しています。

```powershell
dotnet test "ue4ss tool.slnx"
```

```text
통과!  - 실패: 0, 통과: 105, 건너뜀: 0, 전체: 105, 기간: ~450 ms - Ue4ssTool.Tests.dll (net10.0)
```

---

## 🔒 安全性の保証

* **読み取り専用のスキャン**：スキャンの過程でゲームファイルを変更したり実行したりすることは一切ありません。
* **ユーザーによる事前承認**：ファイルの書き込み／削除の前に、影響を受けるファイルの一覧を確認ウィンドウで表示し、承認された場合にのみ実行します。
* **ごみ箱での保持**：MOD ローダーを削除するときは完全に削除せず、Windows のごみ箱に安全に移動します。
* **管理者権限は不要**：通常のユーザー権限で、すべての Steam ライブラリを操作できます。

