[한국어](../docs/development-guide.md) · [English](../docs-en/development-guide.md) · [日本語](development-guide.md) · [简体中文](../docs-zh-CN/development-guide.md)

> このドキュメントは韓国語版の翻訳です。

# 開発・テストガイド (Development Guide)

このドキュメントは、`ue4ss tool` をローカル環境でビルド・実行・テストし、機能を拡張したい開発者向けのガイドです。

---

## 1. 開発環境の要件

* **OS**: Windows 10 バージョン 1809 以降または Windows 11（x64）
* **SDK**: [.NET 10 SDK](https://dotnet.microsoft.com/download)
* **推奨 IDE**: Visual Studio 2026 / 2022 最新版または VS Code（C# Dev Kit 拡張機能）

---

## 2. ビルドと実行

### ソリューションのビルド
```powershell
dotnet build "ue4ss tool.slnx"
```

### アプリケーションの実行
```powershell
dotnet run --project "ue4ss tool/ue4ss tool.csproj"
```

---

## 3. 単体テスト (xUnit)

`Ue4ssTool.Tests` プロジェクトには合計 92 個の単体テストが含まれており、実際のゲームインストールがなくてもモックファイルシステム（`FakeLibrary`）を通じてすべての検出およびインストールロジックを迅速かつ安全に検証します。

### 全テストの実行
```powershell
dotnet test "ue4ss tool.slnx"
```

### テストスイートの構成

| テストファイル | 検証項目 |
|---|---|
| [FakeLibrary.cs](file:///h:/source/repos/ue4ss%20tool/Ue4ssTool.Tests/FakeLibrary.cs) | 一時フォルダに Steam ライブラリ（`steamapps/common`、`libraryfolders.vdf`、`appmanifest`）および仮想ゲームツリー（UE4/5/3）を生成するフィクスチャ |
| [DetectionTests.cs](file:///h:/source/repos/ue4ss%20tool/Ue4ssTool.Tests/DetectionTests.cs) | プロジェクトルート探索、Shipping exe 優先順位判定、IoStore およびアンチチート検出 |
| [EngineVersionTests.cs](file:///h:/source/repos/ue4ss%20tool/Ue4ssTool.Tests/EngineVersionTests.cs) | `FILEVERSION` パース、4MB チャンクおよび 64B オーバーラップバイトストリームスキャン、破損バイナリ例外処理 |
| [InstallerTests.cs](file:///h:/source/repos/ue4ss%20tool/Ue4ssTool.Tests/InstallerTests.cs) | Zip 解析、Preflight 競合検証、アップデート時のユーザー MOD 保持、無効化トグル、ごみ箱削除検証 |
| [Ue4ssSettingsTests.cs](file:///h:/source/repos/ue4ss%20tool/Ue4ssTool.Tests/Ue4ssSettingsTests.cs) | ini ファイルの BOM 保持、改行コード維持、`[Debug]` セクション内のコンソール設定強制変更 |
| [Ue4ssStateTests.cs](file:///h:/source/repos/ue4ss%20tool/Ue4ssTool.Tests/Ue4ssStateTests.cs) | `dwmapi.dll` 製品名検査、Subfolder vs Flat レイアウト判別、`.disabled` 状態識別 |
| [ReleaseTests.cs](file:///h:/source/repos/ue4ss%20tool/Ue4ssTool.Tests/ReleaseTests.cs) | GitHub リリース JSON パースおよびパッケージ識別ロジック検証 |

---

## 4. Avalonia UI 開発時の留意事項

* **コンパイルバインディング (`AvaloniaUseCompiledBindingsByDefault`)**:
  * [ue4ss tool.csproj](file:///h:/source/repos/ue4ss%20tool/ue4ss%20tool/ue4ss%20tool.csproj) で `<AvaloniaUseCompiledBindingsByDefault>true</AvaloniaUseCompiledBindingsByDefault>` が有効になっています。
  * XAML でデータバインディングを行う際は `x:DataType` を明示する必要があり、コンパイル時に妥当性が検証されます。
* **UI スレッドと非同期処理**:
  * ディレクトリスキャンや大容量バイナリバイトストリーム探索はバックグラウンドスレッド（`Task.Run`）で実行しないと UI が停止します。
  * 進捗状況の更新は必ず `Dispatcher.UIThread.Post(...)` を通じてメインスレッドへディスパッチします。
* **Internal メンバーへのアクセス**:
  * コアロジック（`UnrealInspector`、`Ue4ssInstaller` など）の多くの内部ヘルパーは `internal` として宣言されており、`[assembly: InternalsVisibleTo("Ue4ssTool.Tests")]` を通じてテストプロジェクトから直接アクセスして検証できます。
