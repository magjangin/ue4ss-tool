[한국어](../docs/overview.md) · [English](../docs-en/overview.md) · [日本語](overview.md) · [简体中文](../docs-zh-CN/overview.md)

> このドキュメントは韓国語版の翻訳です。

# 概要 (Overview)

`ue4ss tool` は、インストールされた Steam ゲームの中から **Unreal Engine（Unreal Engine 4/5/3）のゲームを自動で検出し、[RE-UE4SS](https://github.com/UE4SS-RE/RE-UE4SS) MOD ローダーをインストール・アップデート・削除・無効化** できるようにする Windows デスクトップ GUI ツールです。

---

## 1. 解決しようとする課題

Unreal Engine ベースのゲームに UE4SS MOD ローダーを手動で導入する際にモッダーが直面する代表的な問題点を解決します。

### ① 実際のゲーム実行ファイルの深い配置
大多数の Unreal Engine ゲームでは、インストールルートフォルダにある `<ゲーム>.exe` は実際の本体ではなく、スプラッシュ画面を表示したりランチャーとして機能したりする軽量なラッパー（Wrapper）です。
実際のゲームロジックとエンジンコードを含むバイナリは、次のような深いサブパスにあります：
```
<インストールフォルダ>\<ProjectName>\Binaries\Win64\<ProjectName>-Win64-Shipping.exe
```
UE4SS は DirectX/Windows API プロキシ DLL（`dwmapi.dll`）方式で動作するため、**実際のゲームバイナリが配置されているフォルダ** にインストールしてこそプロセス開始時に読み込まれます。最上位フォルダにインストールしても一切動作しません。

### ② バージョン別インストールレイアウトの混乱
UE4SS はバージョンによってフォルダ配置方式が異なります：
* **最新実験版 (v3.0.1+ Experimental)**: `dwmapi.dll` のみを exe の横に置き、残りの本体（`UE4SS.dll`、`UE4SS-settings.ini`、`Mods/`）は `ue4ss\` サブフォルダに隔離。
* **旧安定版 (v3.0.x Stable)**: すべてのファイル（`UE4SS.dll`、`Mods/` など）が exe のすぐ横に共存（Flat）。
* **レガシー (v2.x)**: `xinput1_3.dll` プロキシを使用。

この 2 つが同じフォルダに混在すると深刻なクラッシュが発生したり、どの MOD が読み込まれているのか追跡しにくくなったりします。

### ③ バニラ配布版のコンソールウィンドウ無効化
GitHub で提供されている標準の RE-UE4SS リリースでは、`UE4SS-settings.ini` のデバッグ／GUI コンソール設定がデフォルトで `0`（オフ）になっています：
```ini
[Debug]
ConsoleEnabled = 0
GuiConsoleEnabled = 0
GuiConsoleVisible = 0
```
そのため、モッダーが UE4SS をインストールしてゲームを起動しても、MOD ローダーが正常に動作しているかを直感的に確認できません。

### ④ MOD アップデートおよび削除時のリスク
* アップデート時にユーザーが自分で作成・追加した `Mods/` フォルダ内の MOD ファイルや `mods.txt` 設定が上書きされて失われるリスクがあります。
* 削除時にゲーム本体のファイルと混在している場合、誤って必須バイナリを消してしまいゲームを再検証（整合性チェック）しなければならなくなる不便さがあります。

---

## 2. 主な機能と利点

| 機能 | 説明 |
|---|---|
| **高速スキャン** | レジストリと `libraryfolders.vdf`、ドライブルートの保存コピーを探索し、900 本以上のライブラリからも 1〜2 秒以内に Unreal ゲームのみを抽出 |
| **精密なエンジン判別** | exe バージョンリソース（`FILEVERSION`）およびバイナリ内の `++UE5+Release-` 文字列スキャンにより正確なエンジンバージョンを導出 |
| **スマートパッケージング** | 最新の実験版・安定版リリースを GitHub からリアルタイムで照会・ダウンロードし、`%LOCALAPPDATA%` にキャッシュ |
| **安全インストール (Preflight)** | 既存インストールとの競合検査、実行中プロセスの検出、誤ったパスへの注入ブロック |
| **コンソール設定の自動パッチ** | インストール／アップデート時に `ConsoleEnabled`、`GuiConsoleEnabled`、`GuiConsoleVisible` を自動で `1` に設定 |
| **ユーザー資産の保護** | アップデート時に `mods.txt`、`mods.json`、既存のカスタム MOD ディレクトリを完全に保持 |
| **ワンクリック無効化** | DLL を削除せず `dwmapi.dll` ↔ `dwmapi.dll.disabled` のリネームで手軽に切り替え |
| **安全な削除** | UE4SS 関連ファイルのみを選別して Windows ごみ箱（Recycle Bin）へ移動（誤削除時も復元可能） |

---

## 3. 技術スタック

* **ターゲットフレームワーク**: `.NET 10`（`net10.0-windows`）
* **言語**: C# 13
* **GUI フレームワーク**: [Avalonia UI](https://avaloniaui.net/) 12.1.2（Fluent Theme、Compiled Bindings 対応）
* **ネットワーク / API**: `System.Net.Http`、GitHub Releases REST API
* **ファイル圧縮 / 操作**: `System.IO.Compression`、`Microsoft.VisualBasic.FileIO.FileSystem`（ごみ箱への安全削除用）
* **単体テスト**: xUnit 2.9（92 件のテストケースを構築）
