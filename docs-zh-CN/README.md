[한국어](../docs/README.md) · [English](../docs-en/README.md) · [日本語](../docs-ja/README.md) · [简体中文](README.md)

> 本文档为韩语原版的翻译。

# ue4ss tool 开发与使用文档

本文档详细说明 **`ue4ss tool`** 的架构、Unreal Engine 判别机制、UE4SS 模组加载器生命周期管理以及开发指南。

---

## 📚 目录

| 文档 | 说明 | 推荐读者 |
|---|---|---|
| **[概述 (Overview)](overview.md)** | 项目目的、解决的痛点、核心功能与技术栈 | 所有用户 / 开发者 |
| **[系统架构 (Architecture)](architecture.md)** | 整体分层结构、数据流水线（扫描与安装）、各模块职责划分 | 开发者 |
| **[Unreal Engine 判别 (Engine Detection)](engine-detection.md)** | 真实游戏 exe 搜索算法、二进制版本/签名分析、反作弊检测 | 引擎分析者 / 模组作者 |
| **[UE4SS 生命周期管理 (UE4SS Lifecycle)](ue4ss-lifecycle.md)** | 安装包布局（Subfolder vs Flat）、设置自动优化、安装・更新・移除・禁用 | 模组作者 / 工具维护者 |
| **[开发与测试指南 (Development Guide)](development-guide.md)** | 构建环境搭建、xUnit 测试（92 个）结构及模拟库（`FakeLibrary`）、贡献指南 | 开发者 |

---

## 🧭 推荐阅读路径

* **想了解 UE4SS 模组安装与使用流程**:
  [概述](overview.md) ➔ [UE4SS 生命周期管理](ue4ss-lifecycle.md)
* **想了解游戏二进制与引擎版本探测逻辑**:
  [Unreal Engine 判别](engine-detection.md)
* **准备修改代码与扩展功能的开发者**:
  [系统架构](architecture.md) ➔ [开发与测试指南](development-guide.md)
