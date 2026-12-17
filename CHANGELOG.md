# 更新日志

本项目遵循 [语义化版本](https://semver.org/lang/zh-CN/)（主版本.次版本.修订号）。

## [1.0.0] - 2026-12-17

首个公开发布版本。

### 新增

- **OpenUnlocker.Core**（net8.0 跨平台纯托管库）
  - 内嵌勒索软件特征库：81 个家族、162 个去重扩展名特征、10 类加密方案，含别名、勒索信文件名 / 内容标记、算法、可解状态、推荐工具与参考链接；
  - `RansomwareDatabase`：扩展名匹配（大小写不敏感）、勒索信通配符匹配、通用文件名不误报；
  - `FileScanner` + `RansomwareIdentifier`：只读递归扫描、隐藏文件、进度回调、家族聚合；
  - 文件型解密引擎 5 个：`xor-bruteforce`、`keystream-recovery`、`xor-keyed`、`aes-key`、`rc4-key`；
  - 密钥恢复引擎 3 个：`key-search`、`rsa-unwrap`、`pem-extract`；
  - `DecryptService`：批量解密、绝不覆盖原件、剥离勒索扩展名、`.restored` 命名、失败 / 跳过统计；
  - `RecoveryGuide`：8 步通用应急流程与按家族处置建议文本。
- **OpenUnlocker.App**（WinUI 3 / Windows App SDK 1.6 / .NET 8，非打包自包含）
  - 主窗口 `NavigationView` 六个页面：扫描与识别、解密与密钥恢复、勒索软件库、加密方法与引擎、应急恢复指南、关于；
  - 引擎参数表单按 `EngineOption` 动态生成；
  - 密钥恢复成功后自动回填密钥并切换到 `aes-key`（16/24/32 字节时）；
  - 浅色 / 深色主题自适应。
- **测试**：xUnit 45 项，覆盖特征库、全部引擎、扫描与解密服务。
- **文档与 CI**：README、`docs/DECRYPTION-METHODS.md`、`docs/ARCHITECTURE.md`、CONTRIBUTING、SECURITY、GitHub Actions Windows 构建工作流。
- 以 **AGPL-3.0** 协议发布。

[1.0.0]: https://github.com/AevirtCN/OpenUnlocker/releases/tag/v1.0.0