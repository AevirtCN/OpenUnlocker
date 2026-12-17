# 更新日志

本项目遵循 [语义化版本](https://semver.org/lang/zh-CN/)（主版本.次版本.修订号）。

## [1.0.1] - 2026-12-17

吸收《勒索软件解密方法整理——面向开源勒索解密工具开发的资料汇编》（2026-12）与 144 项资料索引。

### 新增

- `docs/RESOURCES.md`：144 项参考资料的可检索索引（官方目录、技术分析、执法与政府指南、学术论文、中文资料、开源实现六大类，含要点与链接）；
- `docs/references/`：资料汇编原文 docx 与资料索引原始 CSV；
- 特征库新增 12 个家族：DoNex / DarkRace / Muse、ESXiArgs、Hakbit、WannaRen、Lorenz、Onyx、Solidbit、Yashma / AstraLocker、WormHole、SnowSoul、.LIVE、lucker；
- 方法库新增 6 类按攻击面归纳的方法：密钥 / 主密钥直接获取、伪随机数种子可预测、间歇加密 / 部分加密重建、运行时密钥托管与止损、内存取证恢复密钥、无密钥数据恢复（方法总数 10 → 16）；
- 「应急恢复指南」与「关于」页补充 No More Ransom 中文目录、KISA、CyberArk White Phoenix、CISA ESXiArgs-Recover 等资源与资料来源。

### 修订

- 依据资料汇编更新 Hive（v1–v4 密钥流复用与 KISA/FBI；v5 Rust 改版失效）、Akira（Windows 早期版本 / Linux 时间戳种子）、Black Basta（SRLabs Black Basta Buster 与适用边界）、Babuk（源码泄露私钥、Tortilla 变种与 Avast 2024-01 更新）、BianLian、Rhysida、Chaos（Truesec TSDecryptors 与 Rfc2898DeriveBytes 静态盐）、GandCrab（v1 与 v4–5.2 FBI 主密钥）、REvil（Bitdefender 2021-09 通用解密器）、Shade/Troldesh（改为可免费解密，75 万+ 密钥公开）、WannaCry（WanaKiwi 适用条件）、Conti、STOP/Djvu 等条目的状态、算法、工具、链接与适用边界；
- 特征库统计：93 个家族、172 个去重扩展名特征、16 类方法；状态分布 可免费解密 20 / 部分可解 54 / 需要专属密钥 18 / 暂无方案 1；
- 测试由 45 项增至 57 项（新增扩展名/勒索信/方法回归用例）。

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

[1.0.1]: https://github.com/AevirtCN/OpenUnlocker/releases/tag/v1.0.1
[1.0.0]: https://github.com/AevirtCN/OpenUnlocker/releases/tag/v1.0.0