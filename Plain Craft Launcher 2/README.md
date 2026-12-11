# Plain Craft Launcher 2 — 主工程

PCL_xyaDW 的启动器本体，**VB.NET WPF** 项目，目标框架 .NET Framework 4.8。

## 目录说明

| 目录 / 文件 | 说明 |
|---|---|
| `FormMain.xaml(.vb)` | 主窗口与标题栏（启动 → 联机 β → 下载 → 设置 → 更多），以及首次启动的**用户协议授权窗口**（需等待 10 秒 + 阅读到协议底部 + 勾选同意） |
| `Application.xaml(.vb)` | 应用入口：全局资源字典与主题、单实例互斥锁（`PCL_xyaDW_SingletonMutex`，独立于原版 PCL）、窗口查找 |
| `Pages\` | 各功能页面，每个页面为 xaml + xaml.vb 一对，见下表 |
| `Modules\` | 业务逻辑模块，见下表 |
| `Controls\` | 自定义控件：MyButton、MyCard、MyListItem、MyMsgBox 弹窗、动画辅助等 |
| `Images\` | 内置图片资源（Logo、页面图标、鸣谢头像） |
| `My Project\` | 工程属性（程序集信息、UAC 清单） |
| `Resources\` | 字体等静态资源 |

## Pages\ 各页面

| 目录 | 内容 |
|---|---|
| `PageLaunch` | 启动页：版本选择、启动按钮、正版 / 离线 / Authlib-Injector / 统一通行证登录 |
| `PageLink` | **联机页（PCL_xyaDW 新增）**：基于陶瓦联机的跨启动器联机，含状态机轮询、防火墙规则添加、创建房间指引 |
| `PageDownload` | 下载页：Mod / 整合包 / 资源包 / 光影包 / 数据包的搜索与安装 |
| `PageInstance` | 版本设置：游戏本体、组件管理、「游戏资源」分组（存档 / 截图 / Mod 管理 / 资源包 / 光影包 / 投影原理图 / 服务器，转写自 [PCL-CE](https://github.com/PCL-Community/PCL-CE)） |
| `PageSetup` | 设置页：启动 / 界面 / 下载（含**游戏本体下载源**，PCL_xyaDW 新增）/ 联机 / 系统 |
| `PageOther` | 更多页：帮助、关于与鸣谢、上游版权及法律信息、许可与版权声明 |
| `PageSelect` / `PageSpeed` | 版本选择浮层、下载速度浮层 |

## Modules\ 各模块

| 目录 / 文件 | 内容 |
|---|---|
| `Base\` | 基础设施：动画系统、日志（PclLogger）、注册表设置存储、网络基础 |
| `Minecraft\` | 核心业务：游戏启动（ModLaunch）、资源下载与**自定义下载源解析**（ModDownload）、版本管理、整合包安装 |
| `ThirdParty\` | 封装的第三方接入 |
| `ModSecret.vb` | 密钥与标识管理（OAuthClientId、CurseForge Key 均从环境变量读取，仓库不含任何密钥）、UA、注册表路径 `Software\PCL_xyaDW` |
| `ModMain.vb` | 弹窗与提示（MyMsgBox / Hint） |
| `ModEvent.vb` / `ModMusic.vb` / `ModDevelop.vb` | 事件系统、音乐播放、开发 API |

## PCL_xyaDW 相对上游的主要改动位置

- 联机：`Pages\PageLink\PageLinkMain.xaml.vb`（陶瓦调用层、状态机轮询、防火墙规则）
- 下载源：`Pages\PageSetup\PageSetupDownload.*`、`Modules\Minecraft\ModDownload.vb`
- 协议授权窗口：`FormMain.xaml.vb`（`ShowEulaDialog`）
- 与原版隔离：`Modules\ModSecret.vb`（注册表 / UA / 反馈邮箱）、`Application.xaml.vb`（互斥锁）、窗口标题

## 编译

直接编译上层 `Plain Craft Launcher 2.sln`，或在本目录执行：

```powershell
msbuild "Plain Craft Launcher 2.vbproj" -p:Configuration=Release -m
```
