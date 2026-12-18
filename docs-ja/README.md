[한국어](../docs/README.md) · [English](../docs-en/README.md) · [日本語](README.md) · [简体中文](../docs-zh-CN/README.md)

> このドキュメントは韓国語版の翻訳です。

# ue4ss tool 開発・利用ドキュメント

このドキュメントでは、**`ue4ss tool`** の構造、Unreal Engine 判別メカニズム、UE4SS MOD ローダーのライフサイクル管理および開発ガイドを詳しく説明します。

---

## 📚 目次

| ドキュメント | 説明 | 対象読者 |
|---|---|---|
| **[概要 (Overview)](overview.md)** | プロジェクトの目的、解決する課題、主要機能および技術スタック | すべてのユーザー / 開発者 |
| **[システムアーキテクチャ (Architecture)](architecture.md)** | 全体のレイヤー構造、データパイプライン（スキャンおよびインストール）、モジュール別責務分離 | 開発者 |
| **[Unreal Engine 判別 (Engine Detection)](engine-detection.md)** | 実際のゲーム exe 探索アルゴリズム、バイナリバージョン／シグネチャ解析、アンチチート検出 | エンジン解析者 / モッダー |
| **[UE4SS ライフサイクル管理 (UE4SS Lifecycle)](ue4ss-lifecycle.md)** | パッケージレイアウト（Subfolder vs Flat）、設定の自動最適化、インストール・アップデート・削除・無効化 | モッダー / ツール保守者 |
| **[開発・テストガイド (Development Guide)](development-guide.md)** | ビルド環境構築、xUnit テスト（92 件）の構成およびモックライブラリ（`FakeLibrary`）、コントリビューションガイド | 開発者 |

---

## 🧭 おすすめの読み方

* **UE4SS モッディングとインストールフローを理解したい場合**:
  [概要](overview.md) ➔ [UE4SS ライフサイクル管理](ue4ss-lifecycle.md)
* **ゲームバイナリおよびエンジンバージョン検出ロジックを知りたい場合**:
  [Unreal Engine 判別](engine-detection.md)
* **コード修正や機能拡張を準備する開発者の場合**:
  [システムアーキテクチャ](architecture.md) ➔ [開発・テストガイド](development-guide.md)
