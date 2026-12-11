# Plain Craft Launcher 2_xya Derivative Work (PCL_xyaDW)

当前版本：**Beta 0.5.0**（基于原版 PCL2 正式版 2.99.0.0 开源代码二次开发）

独立开发者 **xiaoyana** 基于 [Plain Craft Launcher 2](https://github.com/Meloong-Git/PCL2) 开源代码二次开发的第三方 Minecraft 启动器。

> **代码来源说明**：因作者无过多时间与精力，本项目的**大部分代码由 AI 编写**，作者负责需求设计、审核、测试与整体把控。

> **声明**：本项目是第三方基于 PCL 独立进行二次创作的产物，与原版 PCL、PCL CE 及其开发者龙腾猫跃**没有任何隶属或授权关系**。使用中遇到的任何问题请勿提交至官方仓库，请发送邮件至 **woshixiaoyana@proton.me**（建议附上启动器日志 Log1~5.txt）。

**非 Minecraft 官方产品。未经 MOJANG 或 MICROSOFT 批准，也不与 MOJANG 或 MICROSOFT 关联。**

## ⚠️ 当前限制（等待审批）

- **正版登录暂时不可用**：微软正版登录所需的 Azure 应用正在等待 Mojang 审批，审批通过后将自动恢复。在此之前可以使用**离线登录**正常启动游戏
- **CurseForge 官方源暂时不可用**：正在等待 CurseForge 审批。**解决方案**：在「设置 → 下载」中把 Mod 下载源切换为**「尽量使用镜像源」**，即可正常搜索和下载 Mod、整合包等资源（镜像源无需 API Key）

---

## 主要特性

### 陶瓦联机（β）

- 基于 [Terracotta | 陶瓦联机](https://github.com/burningtnt/Terracotta)（底层 [EasyTier](https://github.com/EasyTier/EasyTier) 组网）的**跨启动器联机**：任何内置陶瓦的启动器均可互通
- 启动器**不打包、不修改、不链接**陶瓦——运行时从陶瓦官方 Release 下载原封二进制（含国内镜像备用），以独立进程 `--hmcl2` 委托模式调用
- 启动前自动检测并（经 UAC 提权）添加防火墙出入站规则 `Terracotta TaoWa Link`
- 实时轮询陶瓦 `/state` 接口展示状态：等待房主、扫描房间、加入中、联机成功、异常分类提示
- 读取 `difficulty` 字段（由双方 NAT 环境计算）分级提示：网络良好走 P2P 直连；网络不足走公共中继转发并明确提示；公共服务器繁忙时给出等待建议
- 标题栏新增「联机 β」入口（位于启动与下载之间），页面底部注明测试阶段与陶瓦支持声明
- 创建房间时弹出操作指引（如何让朋友通过联机码加入）

### 游戏本体自定义下载源（合规设计）

- **不内置任何 Minecraft 游戏本体（client.jar）下载地址**——这是公开合规要求，游戏本体一律通过用户自行配置的下载源获取
- 支持四种下载源格式的自动识别与解析：
  1. 版本清单 JSON（`versions` 数组，自动两跳解析）
  2. 版本 JSON（`downloads.client.url` 直链）
  3. `{version}` / `{hash}` 占位符模板（hash 取版本 JSON 的 SHA1）
  4. 纯镜像基址（自动拼接路径）
- 自定义源管理：新增、修改、删除（保存为新源 / 更新当前源）
- 未配置下载源时，下载游戏本体前会引导用户前往设置页添加
- `{version}` 占位符使用**原版版本号**（如 26.4）而非实例名（如 26.4-Fabric 0.20.1），合并安装时自动写入 `clientVersion` 字段

### 与原版 PCL 完全隔离

| 隔离项 | 说明 |
|---|---|
| 注册表 | 使用独立的 `HKCU\Software\PCL_xyaDW`，与原版 PCL 互不读写（账号、设置天然分离） |
| 单实例互斥锁 | 独立 Mutex `PCL_xyaDW_SingletonMutex`，可与原版 PCL 同时运行 |
| 窗口标题与查找 | `PCL_xyaDW　`，拖放窗口只识别自己的窗口 |
| 网络标识 | User-Agent / Referer 均为 `PCL_xyaDW` 专属标识 |
| 公告与更新 | 不拉取龙猫官方仓库的公告与更新（开源版无更新功能，相关接口为空操作） |
| 反馈渠道 | 报错文案、崩溃引导、投票入口全部指向 xiaoyana 的邮箱，绝不导向官方渠道 |
| 帮助与开源提示 | 启动时提示本启动器为独立二次开发版本，可跳转原版官方仓库 |

### 数据与隐私

- **不收集、不上传任何数据**：上游的匿名遥测模块（Telemetry）整体移除，包括启动、错误日志、游戏崩溃、启动成功/失败、文件下载失败等全部上报调用点
- CurseForge API Key 仅从环境变量 `PCL_CURSEFORGE_API_KEY` 读取，仓库不含任何密钥
- 微软登录 ClientId 支持环境变量 `PCL_MS_CLIENT_ID` 覆盖；登录凭据仅存本地注册表

### 界面调整

- **嵌入式用户协议窗口**：首次启动（或协议更新后）需**等待 10 秒 + 滚动至协议底部 + 勾选「我已阅读并同意」**三个条件全部满足才能继续使用；拒绝则退出启动器。协议全文内嵌，关键条款加粗
- **关于与鸣谢**：新增 xiaoyana 条目（含头像）与「赞助龙猫」按钮（爱发电）；法律信息卡改名「上游版权及法律信息」；移除赞助者名单、匿名数据收集声明等与本项目无关内容；许可与版权声明新增 Terracotta | 陶瓦联机条目
- **设置侧边栏**：新增「下载」子页，收纳下载行为与社区资源卡片，并加入游戏本体下载源管理
- **百宝箱**：提示改为「功能开发中，敬请期待……」
- **主题遮罩**：文案改为「更改主题色是 PCL 官方赞助版的功能，点击下方按钮前往龙腾猫跃爱发电」
- **版本显示**：Beta 0.5.0（关于页显示「当前版本：Beta 0.5.0（413.50）」）

---

## 与原版 PCL2 的代码差异一览

主要改动的文件（相对上游 2.99.0.0 开源版）：

| 文件 / 模块 | 改动内容 |
|---|---|
| `Pages\PageLink\`（新增页面） | 陶瓦联机完整实现：模块下载解压、防火墙规则、`--hmcl2` 进程调用、状态轮询与分级提示、指引弹窗、Beta 标识 |
| `Pages\PageInstance\`（自 PCL CE 转写） | 「游戏资源」分组：存档、截图、Mod 管理、资源包、光影包、投影原理图、服务器——自 [PCL-Community/PCL-CE](https://github.com/PCL-Community/PCL-CE)（C#）转写为 VB.NET，原许可为 Apache License 2.0 |
| `Pages\PageSetup\PageSetupDownload\`（新增页面） | 「下载」设置子页：迁移下载行为/社区资源卡片 + 游戏本体下载源管理（增删改） |
| `Modules\Minecraft\ModDownload.vb` | 下载源占位符解析（四种源类型自动识别）、`{version}` 取原版版本号、不内置 client.jar 地址的合规下载流程 |
| `Pages\PageDownload\ModDownloadLib.vb` | 合并安装时写 `clientVersion` 字段 |
| `FormMain.xaml.vb` | 嵌入式协议授权窗口（10 秒 + 滚动 + 勾选）、更新日志弹窗文案、开源提示弹窗、移除 Telemetry 调用 |
| `Modules\ModSecret.vb` | `RegFolder = "PCL_xyaDW"`（注册表隔离）、独立 UA/Referer、公告更新接口空操作、密钥仅环境变量 |
| `Application.xaml.vb` | 独立单实例互斥锁、窗口查找匹配 |
| `Modules\ModMain.vb` | 反馈渠道改为邮箱、移除 Telemetry |
| `Modules\Base\PclLogger.vb` | 崩溃引导文案、移除 Telemetry 调用 |
| `Modules\Minecraft\ModCrash.vb`、`Modules\Base\ModNet.vb` | 移除崩溃/下载失败遥测上报 |
| `Pages\PageOther\PageOtherAbout.xaml(.vb)` | 关于页重构（xiaoyana 条目、赞助龙猫按钮、陶瓦许可条目、清理赞助者卡） |
| `Pages\PageOther\PageOtherLeft.xaml.vb` | 反馈三按钮（日志文件夹/复制邮箱/取消）、投票暂未开放提示 |
| `Pages\PageSetup\Settings.vb` | 新增 `SystemOpenSourceHintShown`、`SystemEulaVersion`、下载源相关设置项；移除遥测开关 |
| `Pages\PageSetup\PageSetupSystem.xaml` | 移除匿名数据收集复选框 |
| `Pages\PageSetup\PageSetupUI.xaml` | 主题遮罩文案与按钮 |
| `Pages\PageOther\PageOtherTest.xaml(.vb)` | 百宝箱提示文案 |
| `FormMain.xaml`、`ModBase.vb` | 窗口标题、版本号 Beta 0.5.0 |

**未改动**：Minecraft 正版购买劝导逻辑（`McLaunchPrecheck`）完整保留，符合上游《PCL 存储库合理使用指南》重度使用第 4 条要求；主色调保持蓝色（第 5 条）。

---

## 构建

- Windows 10+，需 [.NET Framework 4.8 Developer Pack](https://dotnet.microsoft.com/download/dotnet-framework/net48) 与 Visual Studio 2022（含 VB.NET 桌面开发工作负载）
- 使用 Visual Studio 打开 `Plain Craft Launcher 2.sln` 直接生成，或命令行：

```powershell
msbuild "Plain Craft Launcher 2.vbproj" -p:Configuration=Release -m
```

- 可选环境变量：
  - `PCL_MS_CLIENT_ID`：微软登录 ClientId（不设置则微软正版登录不可用，离线登录不受影响）
  - `PCL_CURSEFORGE_API_KEY`：CurseForge API Key（不设置则 CurseForge 官方源不可用，自动改用镜像源）
- 仓库中**不包含任何密钥**

## 目录结构

```
├─ Plain Craft Launcher 2.sln     解决方案入口（Visual Studio 打开即可加载全部项目）
├─ Plain Craft Launcher 2\        启动器主工程（VB.NET WPF / .NET Framework 4.8，全部界面与逻辑）
│  ├─ FormMain.xaml(.vb)          主窗口、标题栏、协议授权窗口（首次启动需同意用户协议）
│  ├─ Application.xaml(.vb)       应用入口：全局主题、单实例互斥锁（PCL_xyaDW 专用，与原版 PCL 不冲突）
│  ├─ Pages\                      各页面（见下方说明）
│  ├─ Modules\                    功能模块（见下方说明）
│  ├─ Controls\                   自定义控件（MyButton / MyCard / MyListItem / 弹窗……51 个文件）
│  ├─ Images\                     内置图片资源（Logo、页面图标、鸣谢头像等）
│  ├─ My Project\                 工程属性（程序集信息、清单）
│  └─ Resources\                  字体等静态资源
├─ MeloongCore\                   龙腾猫跃的公共基础库（Apache 2.0，来自 Meloong-Git/MeloongCore 的副本）
├─ PCLCS\                         C# 辅助类库（Java 检测、启动参数、MC 版本解析等）
├─ .github\                       GitHub 配置（CI 工作流、Issue 模板、赞助设置）
├─ PCL_GUIDE.md                   上游《PCL 分发有限许可》与《存储库合理使用指南》原文
├─ PCL_xyaDW-用户协议与免责声明.html  完整协议文档（与启动器内嵌授权窗口内容一致，可用浏览器直接打开）
├─ LICENSE                        本项目新增代码的 MIT 许可（范围限定，不含上游代码）
└─ README.md                      本文件
```

**Pages\ —— 各页面**（每页为 xaml + xaml.vb 一对）

| 目录 | 内容 |
|---|---|
| `PageLaunch` | 启动页：版本选择、启动按钮、正版 / 离线 / 第三方登录 |
| `PageLink` | **联机页（xyaDW 新增）**：陶瓦联机调用、状态机轮询、防火墙规则、创建房间指引 |
| `PageDownload` | 下载页：Mod / 整合包 / 资源包 / 光影包 / 数据包搜索安装 |
| `PageInstance` | 版本设置：游戏本体、版本管理、**游戏资源分组**（存档 / 截图 / Mod 管理 / 资源包 / 光影包 / 投影原理图 / 服务器，转写自 PCL-CE） |
| `PageSetup` | 设置页：启动 / 界面 / 下载（含 **游戏本体下载源**，xyaDW 新增）/ 联机 / 系统 |
| `PageOther` | 更多页：帮助、关于与鸣谢、许可与版权声明、测试（投票） |
| `PageSelect` / `PageSpeed` | 版本选择浮层与下载速度浮层 |

**Modules\ —— 功能模块**

| 目录/文件 | 内容 |
|---|---|
| `Base` | 基础设施：动画系统、日志、注册表设置存储、网络基础 |
| `Minecraft` | 核心业务：游戏启动（ModLaunch）、资源下载与下载源解析（ModDownload）、版本管理、整合包安装 |
| `ThirdParty` | 封装的第三方接入 |
| `ModSecret.vb` | 密钥与标识管理（全部从环境变量读取，仓库不含密钥）、注册表路径隔离 |
| `ModMain` / `ModEvent` / `ModMusic` / `ModDevelop` | 提示弹窗、事件系统、音乐播放、开发 API |

**MeloongCore\ 内容**：`Shared\` 通用工具（日志、配置、限速 / 重试 Worker、加解密、文件与路径工具、MS Delta 差分）、`Wpf\` WPF 辅助、`Tests\` 单元测试

**PCLCS\ 内容**：`Java.cs` Java 检测、`Launch\` 启动工具（JavaWrapper / LwjglUnsafeAgent）、`Minecraft\` MC 版本解析与安装清单、`Resource\` MC 百科 Wiki 数据

> 每个文件夹内有各自的 README.md，点进去可看详细说明。

## 署名与致谢

- **[龙腾猫跃](https://space.bilibili.com/11343203)**：Plain Craft Launcher 的开发者，本项目基于其开源的 PCL2 代码构建。欢迎[赞助龙猫](https://meloong.com/afd/a/LTCat)！
- [bangbang93](https://bmclapi.bangbang93.com)：BMCLAPI 镜像源与 Forge 安装工具
- [MC 百科](https://www.mcmod.cn)：Mod 中文翻译与资料
- [z0z0r4](https://github.com/mcmod-info-mirror)：MCIM 社区资源镜像源
- [EasyTier](https://github.com/EasyTier/EasyTier) / [Terracotta](https://github.com/burningtnt/Terracotta)：联机模块
- [PCL-Community / PCL-CE](https://github.com/PCL-Community/PCL-CE)：版本设置「游戏资源」分组页面（存档 / 截图 / 资源包 / 光影包 / 投影原理图 / 服务器）转写自其 C# 代码
- [00ll00](https://github.com/00ll00/java_launch_wrapper)：Java Launch Wrapper

## 许可证

本仓库采用双层许可结构：

1. **上游代码**（主体）：依《PCL 分发有限许可》与《PCL 存储库合理使用指南》开源，详见根目录 [PCL_GUIDE.md](PCL_GUIDE.md) 及[许可原文](https://shimo.im/docs/rGrd8pY8xWkt6ryW)。上游代码版权归成都瓜皮龙科技有限公司 / 龙腾猫跃所有。本项目遵守该许可的相应要求：
   - 项目名称以 Plain Craft Launcher (PCL) 开头并标注第三方后缀（PCL_xyaDW）
   - 关于页面首位给出龙腾猫跃的署名及赞助链接
   - 未移除 Minecraft 正版购买劝导相关逻辑（McLaunchPrecheck）
   - 未实现与 PCL 赞助解锁功能类似的功能；主色调为蓝色
2. **xiaoyana 新增代码**：依 [LICENSE](LICENSE)（MIT）授权，仅覆盖 xiaoyana 原创编写的新增代码与修改（联机调用层、下载源功能、协议窗口、隔离化改造等），不涵盖上游代码
3. **PCL CE 转写部分**：版本设置「游戏资源」相关页面自 [PCL-Community/PCL-CE](https://github.com/PCL-Community/PCL-CE)（C#）转写为 VB.NET，依其原许可 **Apache License 2.0** 使用并保留署名

`MeloongCore` 目录为 [Meloong-Git/MeloongCore](https://github.com/Meloong-Git/MeloongCore) 的副本，依 Apache License 2.0 许可（见 `MeloongCore/LICENSE.txt`）。
