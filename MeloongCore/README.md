# MeloongCore

龙腾猫跃（Plain Craft Launcher 作者）的**公共基础库**，本目录为其副本，依 **Apache License 2.0** 许可（见 [LICENSE.txt](LICENSE.txt)）。

> 上游仓库：[Meloong-Git/MeloongCore](https://github.com/Meloong-Git/MeloongCore)（以上游原样收录，未作修改）

## 内容

| 目录 / 文件 | 说明 |
|---|---|
| `Shared\` | 通用工具库：`Logger` 日志、`Config` 配置、限速与重试 Worker（`RateLimitedWorker` / `RedoableWorker`）、`CryptographyUtils` 加解密、`FileUtils` / `DirectoryUtils` / `PathUtils` 文件与路径操作、`MsDelta` MS Delta 二进制差分、`OneOf` / `Progress` / `ValueRange` / `ConcurrentList` 基础类型，以及 Web / String / Enumerable / Task / Exception 扩展方法 |
| `Wpf\` | WPF 相关辅助 |
| `Tests\` | 单元测试 |

主工程「Plain Craft Launcher 2」引用此库。
