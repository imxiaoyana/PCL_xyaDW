# PCLCS

C# 辅助类库（类库项目，供主工程「Plain Craft Launcher 2」引用），提供 Minecraft 启动相关的通用能力。

## 内容

| 文件 / 目录 | 说明 |
|---|---|
| `Java.cs` | Java 运行时检测与选择 |
| `Configs.cs` / `Constants.cs` | 配置与常量定义 |
| `Launch\` | 启动工具：`LaunchUtils.cs` 启动参数构建，`JavaWrapper.jar` 与 `LwjglUnsafeAgent.jar` 两个随库分发的辅助 jar |
| `Minecraft\` | MC 相关：`McVersion.cs` 版本解析、`McInstallManifest.cs` 安装清单、`MCUtils.cs` 工具方法、`OptifineHashes.json` OptiFine 哈希数据 |
| `Resource\` | MC 百科（mcmod.cn）Wiki 数据：`WikiEntries.txt` 条目库、`WikiEntry.cs` / `Resource.cs` 数据模型 |
