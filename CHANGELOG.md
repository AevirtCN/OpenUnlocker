# 更新日志

本项目遵循 [语义化版本](https://semver.org/lang/zh-CN/)（主版本.次版本.修订号）。

## [Unreleased]

### 修复

- **修复 `shortkey-bruteforce` 在 AES 等密文上的误报**：此前仅凭 2–3 字节短魔数前缀（`MZ`、`BM`、`GZIP`、`ID3`、`BZh`）即可得分，而 2 字节密钥暴力破解会枚举全部 65536 种前缀，必然在任意密文开头“撞”出 `BM`/`MZ` 并误报成功（例：对合成 WannaCry 的 AES-128-CBC 文件报置信度 0.86，还原结果实为随机乱码）。现在这些短魔数必须通过结构字段复核才计分或被 `Identify` 识别：PE 校验 `e_lfanew` 指向 `PE\0\0`、BMP 校验保留位/像素偏移/DIB 头大小/宽高、GZIP 校验方法字节与保留标志位、ID3 校验版本与 syncsafe 大小、BZIP2 校验 `1AY&SY` 块魔数；`Score` / `StrongScore` / `Identify` 行为保持一致。新增回归测试覆盖短魔数结构校验与“AES-CBC 密文在 1/2 字节 `shortkey-bruteforce` 下必须失败”。

## [1.0.3] - 2026-12-21

引擎大版本更新：新增 3 个文件型解密引擎、全面增强现有引擎，并加入命令行工具与报告导出。

### 新增

- **`shortkey-bruteforce`（短密钥暴力破解，原 `xor-bruteforce` 升级并改名；旧 ID 仍可作别名使用）**：无需密钥即可枚举 1–3 字节固定密钥的 XOR、ADD（密文 = 明文 + 密钥）、SUB（密文 = 明文 − 密钥）循环加密；`mode` 新增 `auto`（三种变换取优），`maxKeyLength` 扩展支持 `3`（约 1 677 万种候选，采用 `Parallel.For` 多核并行 + 文件头魔数预筛 + 高置信签名提前停止）；`keystream-recovery` 的 `mode` 同步新增 `auto`。
- **`stream-cipher-key`（ChaCha20 / XChaCha20 / Salsa20 流密码解密）**：已知 32 字节密钥时还原流密码加密文件；支持 12/8 字节 nonce、24 字节 XChaCha20 nonce（HChaCha20 派生子密钥）、Salsa20 8 字节 nonce、初始块计数器、任意密钥派生与 PBKDF2 盐/迭代。
- **`xtea-key`（TEA / XTEA / XXTEA 密钥解密）**：已知 16 字节密钥时还原 TEA 家族分组密码文件；TEA/XTEA 支持 ECB / CBC、32 或 64 轮、小端或大端字序、IV、PKCS7 / 无填充 / 零填充，XXTEA 支持整文件变长分组，支持密钥派生与 PBKDF2。
- **命令行工具 `OpenUnlocker.Cli`（发布为单文件 `ou.exe`）**：`version / engines / families / methods / guide / scan / decrypt / recover / help`；`scan --out report.md|.json` 导出报告，`decrypt` 默认按 CPU 核数并行且默认输出到 `./OpenUnlocker_Restored`，`recover --private-key @file` 可直接读私钥文件。
- **报告导出 `ReportExporter`**：把扫描结果导出为 Markdown 表格报告或 JSON（中文不转义、表格管道符转义、加密文件清单最多 500 行）。
- **特征库新增 4 个家族（97 个家族 / 188 个去重扩展名）**：AtomSilo / LockFile（`.atomsilo`、`.lockfile`，Avast 免费解密器）、BTCWare（`.btcware`、`.cryptobyte`、`.cryptowin`、`.theva`、`.onyon`，Avast）、Paradise（`.paradise`、`.2k19sys`、`.p3rf0rm4`、`.exploit`、`.immortal`、`.sambo`、`.FC` 等，Salsa20 + RSA-1024，Emsisoft 免费解密器）、8base（`.8base`，Phobos 系载荷，No More Ransom 已列出 Phobos / 8base 解密器，部分可解）；同时修订 Phobos 的工具与链接。状态分布：可免费解密 23 / 部分可解 55 / 需要专属密钥 18 / 暂无方案 1。

### 增强

- **`aes-key`**：新增家族参数预设 `preset=hiddentear`（一键套用 CBC / AES-128 / MD5 / 零 IV / PKCS7）；PBKDF2 盐支持 `saltFormat=hex|base64`；密钥派生新增 `sha384`、`pbkdf2-sha512`（`rc4-key`、`stream-cipher-key`、`xtea-key` 同步支持）。
- **`rsa-unwrap`**：`padding` 默认改为 `auto`，自动依次尝试 PKCS#1 v1.5 → OAEP-SHA1 → OAEP-SHA256 → OAEP-SHA512；私钥额外支持 Base64 编码的 DER。
- **`key-search`**：`cipherLayout` 新增 `iv-suffix`（样本末尾 16 字节为 IV）。
- **文件签名识别 `FileSignatureInspector`**：魔数表由 26 条扩充至 47 条（新增 JPEG2000、BZIP2、XZ、ZSTD、ICO、WMF、WASM、Java Class、LNK、PST、EVTX、CHM、PCAP×2、FLAC、OGG、MP3/ID3、MKV/WebM、PEM、REG、AVIF/HEIC/MOV、WebP 等）；新增 `LooksPlausiblePrefix` 供短密钥暴破预筛；降低弱魔数（<4 字节）与纯文本的误判风险。
- **批量解密 `DecryptService`**：新增 `MaxDegreeOfParallelism` 并行执行（输出路径预先按“不覆盖”规则确定并加锁写出，同名冲突不互相覆盖，结果仍按输入顺序返回）；支持取消令牌；WinUI 应用默认按 `CPU 核数 / 2`（限定 1–8）并行。
- **WinUI 应用**：版本号升至 1.0.3；`shortkey-bruteforce` 恢复出 16/24/32 字节密钥时同样自动切换到 `aes-key`；新引擎与全部新参数由动态表单自动呈现。
- **CI**：`build.yml` 增加构建 / 发布命令行（`win-x64` 自包含单文件 `ou.exe`）、冒烟测试并上传 `OpenUnlocker-cli-win-x64` 制品。

### 测试

- 测试由 57 项增至 **90 项**（新增 `V103EngineTests.cs` 与并行解密用例），全部通过。

## [1.0.2] - 2026-12-19

- README 增加免安装发布包下载入口与真实运行截图（`docs/assets/screenshot-*.png`）；版本号改为动态读取并升至 1.0.2；新增手动触发的宣传截图工作流。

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