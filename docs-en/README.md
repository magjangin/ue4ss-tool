[한국어](../docs/README.md) · [English](README.md) · [日本語](../docs-ja/README.md) · [简体中文](../docs-zh-CN/README.md)

> This is a translation of the Korean document.

# ue4ss tool Development and Usage Documentation

This documentation details the architecture, Unreal Engine detection mechanism, UE4SS mod loader lifecycle management, and development guide for **`ue4ss tool`**.

---

## 📚 Table of Contents

| Document | Description | Audience |
|---|---|---|
| **[Overview](overview.md)** | Project purpose, pain points solved, core features, and tech stack | All users / Developers |
| **[System Architecture](architecture.md)** | Overall layer structure, data pipelines (scan & install), module responsibilities | Developers |
| **[Unreal Engine Detection](engine-detection.md)** | Actual game exe discovery algorithm, binary version/signature analysis, anti-cheat detection | Engine analysts / Modders |
| **[UE4SS Lifecycle Management](ue4ss-lifecycle.md)** | Package layouts (Subfolder vs Flat), automatic settings optimization, install/update/uninstall/disable | Modders / Tool maintainers |
| **[Development & Testing Guide](development-guide.md)** | Build environment setup, xUnit test suite (92 tests) & mock library (`FakeLibrary`), contribution guide | Developers |

---

## 🧭 Recommended Reading Paths

* **If you want to understand UE4SS modding and the installation flow**:
  [Overview](overview.md) ➔ [UE4SS Lifecycle Management](ue4ss-lifecycle.md)
* **If you are curious about game binary and engine version detection logic**:
  [Unreal Engine Detection](engine-detection.md)
* **If you are a developer preparing code changes or feature extensions**:
  [System Architecture](architecture.md) ➔ [Development & Testing Guide](development-guide.md)
