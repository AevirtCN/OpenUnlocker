# 更新日志

本项目遵循 [语义化版本](https://semver.org/lang/zh-CN/)（主版本.次版本.修订号）。

## [1.0.6] - 2026-12-28

程序图标与品牌统一版本（无解密逻辑变更）：给 OpenUnlocker 设计并接入首个正式程序图标。

### 新增

- **程序图标「断开的 O 环 + 钥匙孔」**：延续 README / 宣传物料里「蓝底白环 O」的品牌记号，在环的右上方断开一处并嵌入钥匙孔，寓意「解锁」。纯手写 SVG（`src/OpenUnlocker.App/Assets/AppIcon.svg`，1024×1024：`#3D8BFF → #2563EB → #0EA5E9` 斜向渐变圆角方块底版 + 白色剪影，钥匙孔用 `fill-rule="evenodd"` 镂空透出底版渐变），全程不使用位图生成模型。
- **多尺寸 `AppIcon.ico`**：由同一份 SVG 逐尺寸独立光栅化，生成 16 / 20 / 24 / 32 / 40 / 48 / 64 / 128 / 256 共 9 个尺寸帧（≤128 为 32 位 BMP 帧，256 为 PNG 帧），16px 也保持锐利。
- csproj 增加 `<ApplicationIcon>Assets\AppIcon.ico</ApplicationIcon>`，让 exe 内嵌图标、任务栏与 Alt+Tab 统一使用新图标；`Assets/AppIcon.ico` 与 `Assets/AppIcon.png` 随构建输出复制。
- `MainWindow` 启动时调用 `AppWindow.SetIcon` 兜底设置窗口图标，并把自绘标题栏左侧的字形徽标替换为同一枚图标（文件缺失时自动退回原字形）。

### 说明

- 仅界面与打包资源变更：Core 引擎、特征库（225 家族 / 204 扩展名 / 17 类方法 / 10 引擎）与 108 项自动化测试均未改动。

## [1.0.5] - 2026-12-23

数据与文档扩充版本（无代码逻辑变更）：把 2025–2026 年公开的勒索家族资料、解密工具与解密方法并入特征库与资料索引，覆盖 No More Ransom 目录中的全部家族并修正一批事实错误。

### 新增

- **特征库家族 97 → 225**（扩展名特征 188 → 204，状态：`free` 143 · `partial` 55 · `key` 26 · `none` 1）：补齐 No More Ransom 解密工具目录中此前缺失的 110 余个家族（777、Globe 系、GlobeImposter、JSWorm、CryptON、Popcorn、MafiaWare666、HermeticRansom、HomuWitch、FunkSec、Prometheus、Hive 周边与大量 2015–2020 老家族等），新增 2025–2026 家族 HScript（F6 解密器）、JASS（社区 XOR 解密器）、Dev7 / Micro（unmicro）、Weaxor（`.weax`，Mallox 系）、Citrus（Sn00py）、DeadLock、The Gentlemen、DragonForce、SafePay、Krybit、Sorry（Linux/CVERC 预警）。每个新条目都标注算法说明、可解状态、工具与来源链接。
- **新增第 17 类解密方法 `runtime-randomness-record`（运行时随机数记录与离线重建）**：以 KDDI 総合研究所 Memento（2026-10 开源，记录 CPU 指令型 / 系统调用型 / vDSO 型随机源，事后重放 PRNG 恢复 Qilin、Babuk、DragonForce、Prince）为代表，并在 `docs/DECRYPTION-METHODS.md` 增补第 17 节。
- **资料索引 144 → 174 项**（`docs/references/decryption-resources-174.csv` → `docs/RESOURCES.md`）：新增日本警察厅 Phobos / 8base 解密器、Rhysida 论文与 INSITO、KDDI Memento、F6 HScript、JASS-Decryptor、unmicro、Akira uptime 种子分析、Check Point / BlackFog / ThreatDown 2026 报告、Citrus、Weaxor、RansomHub 残局、Norton 解密工具总览、CVERC “Sorry” 预警等 30 条；分类计数变为 官方目录 18 · 技术分析 60 · 执法与政府 18 · 学术论文 20 · 中文资料 16 · 开源实现 42。

### 修正

- **Rhysida**：`tool` / `url` / `notes` 纠正为 2024-02-12 国民大学（Kookmin University）+ KISA 发布的 Windows 解密器（arXiv:2402.06440，CSPRNG 32 位秒级时间种子；Gen/Avast 2024-02-13 跟进），并补充 ESXi 变种（`srand(time(NULL))` + glibc `rand()`，尾部 0x40C trailer）由 IONSEC INSITO 于 2026-11-07 补上的说明；同步修正 CSV 第 22 项（旧写 2023-08）。
- **Phobos / 8base**：改为日本警察厅 2025-07-18 发布的 PhDec 解密器（附官方英文指南与 No More Ransom 同步上线信息，浏览器可能误报）。
- **LockBit**：补充 No More Ransom 已收录日本警察厅制作的 LockBit 3.0 解密器（适用变体有限）。
- **Qilin / Akira**：补充 2026 年态势（Qilin 在 Check Point Q3 2026 以 366 家居首、仍无公开免费解密器、Memento 仅事前部署有效；Akira Windows 新版以 uptime 计数器作 Yarrow-256 种子）。
- 更新 `README.md` / `README.en.md` / `AboutPage` / `GuidePage` 中的家族、扩展名、方法类别、状态数量、资料条数与文件路径；`attribution` 改为 174 项资料汇编。

### 说明

- 本次只改数据与文档，自动化测试仍为 108 项（`DatabaseTests` 的 `families >= 80`、`ExtensionCount >= 150`、`Methods >= 16` 与特征库一致性校验均满足新数据）；版本号由维护者在 `OpenUnlocker.Core` / `App` / `Cli` 三个 csproj 中升到 1.0.5 并发版。

## [1.0.4] - 2026-12-23

全项目审计版本：逐个模块复查 Core 引擎、扫描器、解密服务、报告导出、命令行与 WinUI 界面，修掉一批边界条件与真实误报缺陷，并补齐对应的回归测试。

### 修复

- **修复 `shortkey-bruteforce` 在 AES 等密文上的误报**：此前仅凭 2–3 字节短魔数前缀（`MZ`、`BM`、`GZIP`、`ID3`、`BZh`）即可得分，而 2 字节密钥暴力破解会枚举全部 65536 种前缀，必然在任意密文开头“撞”出 `BM`/`MZ` 并误报成功（例：对合成 WannaCry 的 AES-128-CBC 文件报置信度 0.86，还原结果实为随机乱码）。现在这些短魔数必须通过结构字段复核才计分或被 `Identify` 识别：PE 校验 `e_lfanew` 指向 `PE\0\0`、BMP 校验保留位/像素偏移/DIB 头大小/宽高、GZIP 校验方法字节与保留标志位、ID3 校验版本与 syncsafe 大小、BZIP2 校验 `1AY&SY` 块魔数；`Score` / `StrongScore` / `Identify` 行为保持一致。新增回归测试覆盖短魔数结构校验与“AES-CBC 密文在 1/2 字节 `shortkey-bruteforce` 下必须失败”。
- **`shortkey-bruteforce` 的 `minScore` 解析失败会变成 0**：`double.TryParse` 解析失败时把 `minScore` 覆盖成 `0`，相当于任何非零得分都算“成功”。现在非法或越界（不在 0–1）的 `minScore` 会直接报错并提示合法取值范围。
- **`shortkey-bruteforce` 失败提示写错变换模式**：指定 `mode=add` / `sub` 但未找到候选时，提示里固定显示 `xor`。已改为报告实际尝试的模式。
- **`xor-keyed` 传入非法 `mode` 时抛未捕获异常**：现在校验 `mode ∈ {xor, add, sub}`，非法值返回友好的失败消息而不是让异常冒泡到上层。
- **`aes-key` / `xtea-key` 的非法枚举参数被静默当作默认值**：`padding`、`ivSource`、`endian` 拼错或传入未知值时以前会悄悄按 `none` / `zeros` / `little` 处理，得到看似成功却完全错误的结果；现在一律校验并报错。
- **`stream-cipher-key` 12 字节 nonce 的计数器静默截断**：ChaCha20（12 字节 nonce）与 XChaCha20 的块计数器只有 32 位，传入 ≥ 2³² 的 `counter` 以前会按低 32 位计算导致解出乱码；现在会直接报错。8 字节 nonce 的 64 位计数器不受影响。
- **`key-search` 的已知明文提示比密文样本长时越界/漏检**：`VerifyAes` 用提示长度去切只有十几二十字节的解密缓冲会抛 `ArgumentOutOfRangeException`；`MatchesRc4` 会拿提示中超出样本长度的字节去比较导致永远匹配不上。现在统一按“实际解出的长度”截断比较，并补了 AES-CBC（iv-prefix）与 RC4 两个回归用例。
- **`key-search` 非法 `algorithms` 值静默返回“未找到”**：现在校验并提示只能是 `aes` / `aes,rc4` / `rc4`。
- **短密钥暴破预筛漏掉 ISO9660 候选**：`LooksPlausiblePrefix` 只看前 8 字节，而 ISO 的 `CD001` 签名位于偏移 `0x8001`，导致预筛与 `Score` 不一致。现在全零开头也会放行（合法 ISO 的头部系统区正是 32 KB 全零），不会引入误报。
- **扫描器不支持单个文件**：README 与 `ou scan --help` 都写明可扫描单个文件，但 `FileScanner.Scan` 只接受目录，`ou scan file.txt` 会直接报“目录不存在”。现在扫描单个文件也可用。
- **扫描器漏掉“通用文件名 + 内容标记”的勒索信**：`README.txt`、`info.txt` 这类通用文件名在只按文件名匹配时被故意忽略（必须结合内容），但扫描器只有在文件名匹配后才读取内容，导致这类勒索信永远不会被识别。现在通用文件名也会读头部内容做标记匹配，同时保留“仅凭通用文件名不算证据”的防误报设计。
- **扫描器枚举目录时异常可能死循环、读取头部可能短读**：枚举器抛错后由 `continue` 改为 `break`（避免反复抛错死循环）；文本头读取由单次 `Read` 改为 `ReadAtLeast`，避免文件未一次读完时漏掉标记。
- **并行解密的进度回调未串行化**：多线程同时回调进度可能造成控制台日志交错或 UI 回调重入，现在用锁串行化。
- **报告导出路径含反引号破坏 Markdown**：根路径里的 `` ` `` 现在会替换为 `'`。
- **特征库数据清理**：`hakbit` / `onyx` / `solidbit` / `yashma-astralocker` 的 `engine` 由 `aes-key（PBKDF2 派生）` 改为真实引擎 ID `aes-key`；`xorist` / `nemucod` 的旧 ID `xor-bruteforce` 改为 `shortkey-bruteforce`；删除 `nefilim` 重复的 `.NEFILIM` 扩展名。新增一致性测试，保证引擎 ID 都能被 `EngineCatalog` 解析、扩展名均为小写且家族内不重复。
- **命令行修复**：`decrypt` 新增 `--plaintext` / `--cipher`，此前完全没有办法给 `keystream-recovery` 提供“已知明文 + 对应密文”这对样本；`--key` 未显式指定 `--key-format` 时改用引擎自身的 `keyFormat` 选项（`ou decrypt xor-keyed --key secret --set keyFormat=utf8` 现在可直接用）；`recover key-search --sample` 在 `cipherLayout=iv-suffix` 时改为读取完整样本文件（IV 在文件末尾，只读前 512 字节永远找不到 IV）；`ReadHead` 改为 `ReadAtLeast`。
- **WinUI 界面修复**：密钥搜索的内存样本读取同样支持 `iv-suffix`（读完整样本，上限 128 MB）；恢复出的密钥为 RC4 时自动切换到 `rc4-key` 而不是一律切到 `aes-key`；样本读取改为 `ReadAtLeast`。

### 测试

- 新增 `V104RegressionTests.cs`，16 项回归用例覆盖上述全部修复；自动化测试总数 92 → **108 项**，全部通过。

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