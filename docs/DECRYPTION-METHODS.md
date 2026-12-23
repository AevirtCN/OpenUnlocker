# 勒索加密方法与内置引擎详解

本文档是 OpenUnlocker「加密方法与引擎」页面的文字版手册：先按 17 类方法说明密钥体系、已知解密思路与代表家族（第 1–10 类按加密方案划分，第 11–17 类按“解密所依赖的弱点”划分，后者整理自《勒索软件解密方法整理》资料汇编，全部 174 项出处见 [RESOURCES.md](RESOURCES.md)），再逐个说明 10 个内置引擎（7 个文件型 + 3 个密钥恢复）的全部参数、取值与典型用法（v1.0.5 增补第 17 类与 Rhysida / KDDI Memento 等新进展）。

> 阅读原则：**“可解”永远取决于密钥是否可恢复**（内存残留、私钥泄露、算法缺陷、已知明文对、弱口令），而不是工具本身。强加密（AES + RSA / ChaCha20 + Curve25519）没有捷径。

---

## 一、17 类方法与加密方案

### 1. AES + RSA 混合加密（主流方案，`aes-rsa`）

- **加密方案**：每个文件用随机对称密钥加密（AES-128/256，CBC/CTR/CFB 等），对称密钥再用攻击者 RSA-2048/4096 公钥包裹后写入文件头或尾部。
- **解密思路**：密码学本身没有捷径——唯一出路是取得受害者专属 RSA 私钥（勒索者泄露 / 被查获 / 解密服务器被端），或从存活进程内存中找到会话密钥。已知明文对无法恢复 AES 会话密钥。
- **代表家族**：Locky、Ryuk、Conti、REvil、LockBit、Cerber、CryptXXX 等绝大多数现代家族。
- **对应引擎**：`key-search`（内存转储中定位会话密钥后交给 `aes-key`）；`rsa-unwrap`（拿到 PEM 私钥后解包会话密钥）。
- **实操要点**：OpenUnlocker 把“定位 / 解包密钥”和“批量解密文件”拆成两步，便于人工核对与分步验证。

### 2. Salsa20 + RSA（STOP/Djvu 体系，`aes-rsa-salsa`）

- **加密方案**：Salsa20 流密码以每文件随机 nonce 加密文件内容；密钥由 RSA 公钥加密后的“私钥信息”决定；无法联网时使用内置离线密钥。
- **解密思路**：离线密钥被公开后可用解密器批量还原（全盘同一离线密钥）；在线密钥唯一且随机，无解。
- **代表家族**：STOP / Djvu 及其数百个扩展名变种。
- **对应引擎**：外部工具（Emsisoft Decryptor for STOP Djvu）；同一密钥流场景可用 `keystream-recovery`。
- **实操要点**：离线模式下勒索信中的 ID 以 `t1` 结尾，这是判断能否免费解密的最快线索。

### 3. ECC（secp256k1）+ AES（`aes-ecc`）

- **加密方案**：ECC 椭圆曲线 Diffie-Hellman 协商出共享密钥，派生 AES 会话密钥加密文件。
- **解密思路**：若主私钥被公布（如 TeslaCrypt 退场时公开），或 ECC 参数存在缺陷（弱随机数 / 共享素因子），可恢复密钥；否则需要受害者私钥。
- **代表家族**：TeslaCrypt v3/v4、部分 Dharma/CrySiS 变体、Telecrypt 等。
- **对应引擎**：外部工具（TeslaDecoder / Kaspersky RakhniDecryptor 等）；拿到对称密钥后用 `aes-key`。
- **实操要点**：TeslaCrypt 作者 2016 年公布主解密密钥后已有免费解密器。

### 4. ChaCha20 + Curve25519 / RSA-4096（RaaS 时代，`chacha-curve25519`）

- **加密方案**：混合方案：ChaCha20 或 AES 加密文件（含间歇加密以提速），Curve25519/RSA 包装密钥；常见“间歇加密”跳过部分数据块。
- **解密思路**：无公开密码学弱点。仅少数家族因密钥泄露、实现错误（如 nonce 重用）、或执法 / 研究者获得主密钥而可解；间歇加密会留下部分明文，但无法还原被加密块。
- **代表家族**：REvil、Conti、LockBit、BlackCat/ALPHV、Royal、Play、Akira、Clop 等。
- **对应引擎**：外部工具（在 No More Ransom 检索）；已知明文对时可用 `keystream-recovery` 尝试流密码 nonce 重用场景。
- **实操要点**：“间歇加密”使文件部分可读，但不等于可解密。

### 5. 流密码 / AES-CTR 的 nonce（IV）重用（`aes-ctr-reuse`）

- **加密方案**：AES-CTR、ChaCha20、RC4 等把密钥流与明文异或；若不同文件复用了同一密钥与 nonce，则密钥流完全相同。
- **解密思路**：已知明文攻击——只要有一个文件的原始版本与加密版本，`keystream = 明文 XOR 密文`，可解密同一密钥流下的其他文件。
- **代表家族**：部分存在 IV 重用的勒索变体、固定密钥流的 XOR 锁文件器。
- **对应引擎**：`keystream-recovery`。
- **实操要点**：样本越长，可恢复的密钥流越长；对周期密钥流（XOR 锁），取满一个周期即可整文件解密。

### 6. RC4 流密码（会话密钥或固定密钥，`rc4`）

- **加密方案**：用 RC4（可能 drop 掉前 768/3072 字节）加密文件；密钥可能由 MD5/SHA 派生。
- **解密思路**：RC4 本身不抗已知明文（密钥流 = 明文 XOR 密文），且早期实现常把密钥硬编码或由弱口令派生；拿到密钥 / 密钥流即可还原。
- **代表家族**：部分 Locky 变体、Telecrypt、早期 CryptXXX、若干脚本木马与开源锁文件器。
- **对应引擎**：`rc4-key`、`keystream-recovery`、`key-search`（`algorithms=aes,rc4`）。
- **实操要点**：RC4 密钥长度不限；派生方式取决于具体家族。

### 7. XOR / ADD 固定短密钥流（`xor-keystream`）

- **加密方案**：把文件字节与固定 1–4 字节（少数更长）密钥循环异或，或做模 256 加法 / 减法。
- **解密思路**：无需密钥即可暴力枚举短密钥（1 字节 256 种、2 字节 65536 种）；更长密钥用已知明文恢复密钥流。
- **代表家族**：Xorist、Nemucod 及大量自制锁文件器。
- **对应引擎**：`shortkey-bruteforce`（原 `xor-bruteforce`）、`xor-keyed`、`keystream-recovery`。
- **实操要点**：Xorist 家族扩展名多变，但勒索信与固定短密钥是共同点。

### 8. 口令派生密钥（PBKDF2 / MD5 / SHA，`password-kdf`）

- **加密方案**：AES/RC4 密钥由用户口令经 MD5、SHA-1/256/512 或 PBKDF2 派生；IV 常为全零、固定值或写在密文前 16 字节。
- **解密思路**：弱口令可字典 / 暴力破解；若口令写在样本或配置里则直接得到。
- **代表家族**：HiddenTear 系开源勒索、自制勒索工具、Alcatraz、部分脚本木马。
- **对应引擎**：`aes-key`（`keyDerivation=md5/sha*/pbkdf2-*`）、`rc4-key`。
- **实操要点**：AES 引擎内置 9 种密钥派生（raw / md5 / sha1 / sha256 / sha384 / sha512 / pbkdf2-sha1 / pbkdf2-sha256 / pbkdf2-sha512）与 4 种 IV 布局，并内置 `hiddentear` 家族预设，覆盖绝大多数口令型实现。

### 9. AES-ECB 单密钥（无随机 IV，`aes-ecb`）

- **加密方案**：整文件（或分块）用同一 AES-ECB 密钥加密，相同明文块产生相同密文块。
- **解密思路**：模式本身泄露结构；结合已知明文块可做代码本分析，但若密钥足够随机仍需恢复密钥本身（内存搜索或泄露）。
- **代表家族**：部分低质量勒索 / 自制加密器。
- **对应引擎**：`aes-key`（`mode=ECB`）。
- **实操要点**：ECB 无 IV，填充通常为 PKCS#7。

### 10. 引导扇区 / MBR / 扇区级加密（`mbr-boot`）

- **加密方案**：不加密单个文件，而是改写 MBR/引导扇区或 NTFS 元数据，启动时要求输入密码；数据本身可能用 Salsa20/XTEA 等按扇区加密。
- **解密思路**：密码型变体（Petya/GoldenEye）可用勒索界面上的 32 位密码解密；擦除密钥型（NotPetya）不可逆；原始 MBR 备份型可重建分区表。
- **代表家族**：Petya、GoldenEye、NotPetya、Bad Rabbit（文件级为主）、部分擦除型 wiper。
- **对应引擎**：外部工具（No More Ransom / 专用 Petya 解密器）。
- **实操要点**：不要在未备份时随意写入磁盘；对 wiper 类先做磁盘镜像再尝试恢复；OpenUnlocker 只处理文件级数据，不直接写引导扇区。

### 11. 密钥 / 主密钥直接获取（`key-disclosure`）

- **思路**：解密能力来自密钥本身的暴露——执法缴获服务器私钥/主密钥、团伙退出公开密钥库、源码泄露带出私钥。按家族与版本维护可注入的主密钥、私钥或“受害者 ID—密钥”映射表，解密前用文件头尾特征校验密钥，并写清覆盖时间窗口。
- **代表案例**：GandCrab v4–5.2（FBI 2019-07 通过 InfraGard 公开三组主密钥）、Shade/Troldesh（2020-04 作者公开 75 万+ 密钥，`shade-team/keys`）、REvil（Bitdefender 2021-09-16 通用解密器，仅 2021-07-13 之前样本）、Hive v1–v4（KISA 2022-06 工具、FBI 2022-07 行动）、LockBit 3.0（Europol 2024-02 联合执法工具）、Babuk/Tortilla（源码泄露含 14 个 ECDH 私钥）。
- **对应引擎**：`rsa-unwrap` → `aes-key` / `rc4-key`；其余使用外部官方解密器。

### 12. 伪随机数种子可预测（`prng-time-seed`）

- **思路**：密钥由可预测的计时器值或弱 PRNG 派生。借助日志中的加密起止时间与文件修改时间缩小种子区间，再用 GPU（CUDA）枚举时间戳，并以已知文件头（如 `%PDF`）验证候选密钥。
- **代表案例**：Akira Linux 版（纳秒级计时器作 Yarrow PRNG 种子，1500 轮 SHA-256 + RSA-4096；2025-03 被 `akira-bruteforce` 以 16 块 RTX 4090 约 10 小时攻破，数日内修补）、Akira Windows 变体（2026-10 公开：以机器 uptime 计数器为 Yarrow-256 种子，盲测 4/4 文件字节级恢复）、Rhysida（Windows 2024-02，CSPRNG 以 32 位秒级时间戳为种子，国民大学 + KISA 解密器 / Gen 跟进；ESXi 2026-11，`srand(time(NULL))` + glibc `rand()`，IONSEC INSITO 以密文尾部 trailer 回放定位“那一秒”，实测 4/4）、lucker（文件修改时间种子 + PDF 文件头验证）、Phobos（PBKDF2 与时间信息弱点，CERT Polska CUDA 概念验证）。
- **对应引擎**：外部枚举工具（`akira-bruteforce` / `phobos-cuda-decryptor-poc` / INSITO）；拿到密钥后用 `aes-key`。

### 13. 间歇加密 / 部分加密的文件重建（`partial-encryption`）

- **思路**：只加密头尾或间隔块，中间保留明文；无需密钥即可重建：对 PDF 流对象删除附加过滤器、拼接文本片段、逆转 hex 与 CMAP 混淆，对 ZIP 结构的 Office 文档重建可解析结构。
- **代表案例**：BlackCat/ALPHV、Play、Qilin/Agenda、BianLian、DarkBit、ESXiArgs、DoNex（>1 MB）、Lorenz（48 字节整数倍文件末尾 48 字节永久丢失）、Onyx（>2 MB 被覆盖为随机数据）、JASS（2026-10，仅前 20,000 字节被 XOR，社区工具内置密钥流即可还原）。
- **对应工具**：CyberArk White Phoenix（开源）、CISA ESXiArgs-Recover（重建 ESXi 配置）。结果是“部分恢复”，应单独报告。

### 14. 运行时密钥托管与行为止损（`runtime-key-escrow`）

- **思路**：在加密发生时截获密钥并保存——PayBreak 钩住 `CryptEncrypt`/`CryptExport` 导出会话密钥、IV、模式并用用户公钥加密后写入只追加密钥库；PRNG 钩子保存随机值（Virus Bulletin 2025；KDDI Memento 在 Linux 上记录随机数请求，见第 17 类）；CryptoDrop/CryptoLock 以过滤驱动监测熵差并暂停可疑进程（实验中位损失约 10 个文件）。
- **对应引擎**：无（属于事前防护，见指南页建议）；被及时阻断的加密更利于内存取证与部分恢复。

### 15. 内存取证恢复密钥（`memory-forensics`）

- **思路**：未重启且勒索进程仍存活时制作内存镜像，搜索生成 RSA 密钥的素数（Wannakey：XP；WanaKiwi：Win XP–Win7 / Server 2008 R2，内嵌 wanadecrypt），或搜索残留的 AES/RC4 会话密钥与 PEM 私钥。
- **代表案例**：WannaCry（需 `wnry.exe`/`wcry.exe` 仍存活、未重启；Win10/2012 以后无效）；对已重启机器无效，窗口极短。
- **对应引擎**：`pem-extract` → `rsa-unwrap`，或 `key-search`。

### 16. 无密钥条件下的数据恢复与替代路径（`no-key-recovery`）

- **思路**：卷影副本 / 系统还原点（`vssadmin list shadows`）、备份、反删除工具；ESXiArgs 用 CISA ESXiArgs-Recover 重建配置；对“先复制、加密副本、再删除原件”或只加密部分字节的样本，从磁盘残留找回部分数据（腾讯云鼎案例找回约六至七成设计图纸，文件前 150 KB 可能丢失，小文件难恢复）。
- **结果定位**：属于“数据恢复”而非解密，应如实标注为部分恢复并说明原因。

### 17. 运行时随机数记录与离线重建（`runtime-randomness-record`）

- **思路**：勒索软件生成文件密钥前会向操作系统或 CPU 索取随机数（`getrandom`、`/dev/urandom`、RDRAND、rdtsc 计时等）。若在加密发生前已部署监控并记录这些随机数请求（原始字节、调用点、时间），事后即可离线重放同一 PRNG 路径得到候选密钥，无需与攻击者交互。属“事前埋点、事后解密”，与第 14 类的运行时密钥托管互补：不钩住密钥 API 本体，而是复现随机数流。
- **代表案例**：KDDI 総合研究所 Memento（2026-10 开源，GPL-2.0-only，Linux / Ubuntu 24.04 / x86-64 验证）：记录阶段监控 CPU 指令型（prefetch / rdtsc 类）、系统调用型（getrandom 等）、vDSO 型三类随机源并写入日志；恢复阶段按日志重生成候选密钥，以文件类型与熵自动判定并批量恢复。模拟验证覆盖 Qilin、Babuk、DragonForce、Prince：Qilin 100 文件 0.36 h、500 文件 45 h 且 100% 恢复；Babuk 需先从进程内存转储提取公钥（准确率 >99.9%），100 文件 11 h、500 文件 54 h。相关论文将在 CSS2026 发表。
- **对应引擎**：无内置引擎；外部工具 `KDDI Memento`（OpenUnlocker 不内置随机数钩子）。
- **局限**：必须事前部署；仅覆盖同一随机数路径的 Linux 家族；仍在论文与专利申请阶段，生产环境需实测验证。

---

## 二、文件型引擎参数详解（7 个）

> 所有引擎都以字节数组为输入、返回 `EngineResult`（成功与否、消息、数据、恢复出的密钥、置信度）。解密服务在批量执行时统一负责：不覆盖原件、剥离已知勒索扩展名、重名追加 `.restored`、统计成功 / 失败 / 跳过；v1.0.3 起支持并行批量执行（`MaxDegreeOfParallelism`，默认串行；命令行默认 CPU 核数，WinUI 默认 CPU 核数的一半且限定 1–8）。

> **v1.0.3 引擎 ID 变更**：`xor-bruteforce` 已升级并更名为 `shortkey-bruteforce`，旧 ID 通过 `EngineCatalog.FindFileEngine` 自动映射，旧脚本无需修改。新增 `stream-cipher-key` 与 `xtea-key`。

### 1. `shortkey-bruteforce` — 短密钥暴力破解（XOR / ADD / SUB，v1.0.3 升级）

| 参数 | 取值 | 默认 | 说明 |
| --- | --- | --- | --- |
| `mode` | `auto` / `xor` / `add` / `sub` | `auto` | 变换模式。`xor`：密文 = 明文 XOR 密钥；`add`：密文 = 明文 + 密钥（解密时减）；`sub`：密文 = 明文 − 密钥（解密时加）；`auto`：依次尝试三种变换并按输出文件头评分取最优（无需知道加密器用的是哪一种；注意 ADD 与 SUB 在 auto 下互为对偶，只需枚举其一的密钥即可）。 |
| `maxKeyLength` | `1` / `2` / `3` | `2` | 枚举的最大密钥长度（字节）。1 字节 256 种、2 字节 65 536 种、3 字节约 1 677 万种候选。 |
| `minScore` | 0–1 小数 | `0.6` | 解密结果的文件签名评分阈值；达到内部 0.985 的“高置信”级别时立即停止枚举并返回。 |

- **实现要点**：3 字节密钥按首字节拆成 256 组并行枚举（`Parallel.For`），每个候选先做 `LooksPlausiblePrefix` 文件头预筛（47 条魔数中长度 ≥4 字节的魔数前缀、`ftyp` 及 UTF-16 BOM 的超集），通过后再完整解密并评分，因此单文件通常 0.5–3 秒。
- **适用**：Xorist、Nemucod 及大量自制 XOR/ADD/SUB 锁。
- **用法**：无需密钥材料，直接添加加密文件并执行。评分器依据文件头魔数（PDF、PNG、JPEG、GIF、ZIP/OOXML、RAR、7Z、OLE、SQLite、MZ、ELF、WASM、PCAP、FLAC、MKV 等 47 条）与纯文本比例判断是否成功；弱魔数（MZ/BMP/GZIP/BZh）与纯文本的基础分已下调，避免错密钥误判。
- **提示**：若文件被去掉了原文件头且无特征，或密钥超过 3 字节，请改用 `keystream-recovery` 并提供一个已知明文样本。

### 2. `keystream-recovery` — 已知明文密钥流恢复

| 参数 | 取值 | 默认 | 说明 |
| --- | --- | --- | --- |
| `mode` | `xor` / `add` / `sub` / `auto` | `xor` | 变换模式：`add` 表示密文 = 明文 + 密钥流，`sub` 表示密文 = 明文 − 密钥流；v1.0.3 新增 `auto`：三种变换都按输出文件头评分，取最优结果。命令行需同时提供已知明文与对应密文：`ou decrypt keystream-recovery --plaintext @原件 --cipher @原件.后缀 --out 输出目录 加密目录`。 |
| `repeat` | `true` / `false` | `true` | 是否把恢复出的密钥流循环用于整个文件；仅在已知明文长度 ≥ 一个完整密钥周期时有意义。 |

- **输入**：必须在「② 已知明文对」中提供同一文件的「已知明文样本」与「对应密文样本」，或在 ③ 的「已知明文提示」中直接填写已知明文文本。
- **原理**：`密钥流 = 明文 XOR 密文`（或对应的加减逆运算）。对固定密钥流（如 Salsa20 同 nonce、XOR 锁），同一组样本恢复出的密钥流可直接解同族其他文件。
- **适用**：STOP/Djvu 在线密钥的已知明文密钥流恢复、固定密钥流 XOR/ADD/SUB 锁。
- **提示**：样本应取文件开头（最可能有已知格式的文件头）；解出的文件若仍只有头部正确，说明密钥流长度不足或该文件的 nonce 不同。

### 3. `xor-keyed` — XOR / ADD / SUB 已知密钥

| 参数 | 取值 | 默认 | 说明 |
| --- | --- | --- | --- |
| `mode` | `xor` / `add` / `sub` | `xor` | 变换模式；`add`：密文 = 明文 + 密钥；`sub`：密文 = 明文 − 密钥。 |
| `keyFormat` | `hex` / `utf8` / `base64` | `hex` | 密钥材料框文本的解码方式（也可由页面上的「密钥格式」下拉框统一指定）。 |
| `repeat` | `true` / `false` | `true` | 密钥短于文件时是否循环复用。 |

- **输入**：在「密钥 / 口令材料」中填写密钥（如 `06 1a 2f`、`0x061a2f` 或文本 `secret`）。
- **适用**：已从样本、内存或源代码中得到固定密钥的 XOR 变种。

### 4. `aes-key` — AES 密钥解密

| 参数 | 取值 | 默认 | 说明 |
| --- | --- | --- | --- |
| `preset` | `custom` / `hiddentear` | `custom` | **v1.0.3 新增**家族参数预设。`hiddentear` 会一键强制使用 HiddenTear 默认参数：CBC / AES-128 / `md5` 派生 / 零 IV / PKCS7（其余下拉项被忽略）；`custom` 表示完全按下面各项取值。 |
| `mode` | `CBC` / `ECB` / `CFB` / `CTR` | `CBC` | 分组模式。`CFB` 为 CFB-128；`CTR` 为计数器模式（无需填充，IV 作为初始计数器）。 |
| `keyBits` | `256` / `128` / `192` | `256` | 密钥长度（位）。 |
| `keyDerivation` | `raw` / `md5` / `sha1` / `sha256` / `sha384` / `sha512` / `pbkdf2-sha1` / `pbkdf2-sha256` / `pbkdf2-sha512` | `raw` | 密钥派生方式。`raw` 表示把输入直接当作原始密钥；**当 `raw` 且输入长度恰为 16 / 24 / 32 字节时按实际长度使用（AES-128 / 192 / 256），无需与 `keyBits` 一致**；其余方式会把输入（任意长度口令）派生为 `keyBits/8` 字节。v1.0.3 新增 `sha384`、`pbkdf2-sha512`。 |
| `ivSource` | `zeros` / `prefix` / `suffix` / `fixed` | `zeros` | IV 来源：全零；密文前 16 字节（解密时剥离）；密文后 16 字节（解密时剥离）；固定值。`ECB` 模式忽略 IV。 |
| `ivHex` | 32 位 Hex | 全零 | `ivSource=fixed` 时使用的 IV。 |
| `padding` | `pkcs7` / `none` / `zero` | `pkcs7` | 填充方式。`none` 要求密文长度为 16 的倍数且不解填充（CTR 模式下无意义）；`zero` 去除尾部 `0x00`。 |
| `saltHex` | Hex / Base64，可空 | 空 | PBKDF2 盐值（仅 `pbkdf2-*` 使用）。 |
| `saltFormat` | `hex` / `base64` | `hex` | **v1.0.3 新增**：盐值的编码格式（有些家族把盐以 Base64 写在勒索信或配置里）。 |
| `iterations` | 整数 | `1000` | PBKDF2 迭代次数。 |

- **输入**：密钥材料 + 格式（`hex` / `base64` / `utf8`）。
- **适用**：已拿到 AES 会话密钥（`key-search` / `rsa-unwrap` 恢复结果会自动填入）后的批量还原；口令型加密器（配合 `md5`/`sha256`/`pbkdf2-*`；HiddenTear 可直接选 `preset=hiddentear`）。
- **调参建议**：
  - 勒索软件会话密钥几乎都是随机 16/24/32 字节，保持 `keyDerivation=raw`、`keyBits` 默认即可（自动适配长度）；
  - 若密文文件前 16 字节不是明显数据而是随机块，且模式为 CBC，尝试 `ivSource=prefix`；若末尾 16 字节是随机块，试 `suffix`；
  - 若解密结果开头有乱码但后面出现明文结构，多半是 IV 取错，试 `ivSource=prefix` / `suffix`；
  - 若解密结果末尾多出 1–16 字节乱码，试 `padding=none` 或 `zero`。

### 5. `rc4-key` — RC4 密钥解密

| 参数 | 取值 | 默认 | 说明 |
| --- | --- | --- | --- |
| `keyDerivation` | `raw` / `md5` / `sha1` / `sha256` / `sha384` / `sha512` / `pbkdf2-sha1` / `pbkdf2-sha256` / `pbkdf2-sha512` | `raw` | 密钥派生方式（v1.0.3 新增 `sha384`、`pbkdf2-sha512`）。 |
| `drop` | `0` / `256` / `768` / `3072` | `0` | 丢弃密钥流开头的字节数（RC4-drop 变体常用 768 或 3072）。 |

- **输入**：密钥材料 + 格式。
- **适用**：RC4 会话密钥（可由 `key-search` 的 `algorithms=aes,rc4` 找出）或口令派生的 RC4 加密器。

### 6. `stream-cipher-key` — ChaCha20 / XChaCha20 / Salsa20 流密码解密（v1.0.3 新增）

| 参数 | 取值 | 默认 | 说明 |
| --- | --- | --- | --- |
| `algorithm` | `chacha20` / `xchacha20` / `salsa20` | `chacha20` | 流密码算法。`chacha20` 为 RFC 8439 风格（32 位计数器 + 96 位 nonce，也兼容原版 64 位计数器 + 64 位 nonce，见 `nonceHex`）；`xchacha20` 为 192 位 nonce 扩展（用 HChaCha20 由前 16 字节 nonce 派生会话子密钥，剩余 8 字节加 4 字节零作为 IETF nonce）；`salsa20` 为 64 位 nonce + 64 位块计数器。 |
| `keyDerivation` | 同 AES 的 9 种 | `raw` | `raw` 把输入直接当作 32 字节原始密钥；其余方式（含 PBKDF2）会把口令派生为 32 字节密钥。 |
| `nonceHex` | Hex，可空 | 空（全零） | 长度要求：`chacha20` 12 字节或 8 字节（8 字节时按原版：8 字节 nonce + 64 位块计数器）；`xchacha20` 24 字节；`salsa20` 8 字节。 |
| `counter` | 整数（块序号） | `0` | 初始块计数器：ChaCha20 从该块号开始生成密钥流；Salsa20 为其 64 位计数器初值。 |
| `saltHex` | Hex，可空 | 空 | PBKDF2 盐值（仅 `pbkdf2-*` 使用）。 |
| `iterations` | 整数 | `1000` | PBKDF2 迭代次数。 |

- **输入**：32 字节密钥（密钥材料 + 格式 hex/base64/utf8；utf8 需配合派生方式，或恰好 32 字节原文）。
- **适用**：拿到 ChaCha20 / XChaCha20 / Salsa20 密钥后的批量还原——例如密钥泄露或内存取证得到的会话密钥、Black Basta 类 keystream 复用场景（先用 `keystream-recovery` 或从内存中得到 64 字节 keystream 等价于密钥流，再对同族其他文件套用），以及 STOP/Djvu 等 Salsa20 变种在获得主密钥后的还原。算法已用 pycryptodome 3.20.0 生成的参考向量在单元测试中逐字节校验。
- **提示**：nonce 通常与密文一起存放（文件头/尾或附加配置文件）；若 nonce 全零则留空即可。XChaCha20-Poly1305 若带 16 字节认证标签需先剥离（本引擎只做流加密/解密本体）。

### 7. `xtea-key` — TEA / XTEA / XXTEA 密钥解密（v1.0.3 新增）

| 参数 | 取值 | 默认 | 说明 |
| --- | --- | --- | --- |
| `algorithm` | `xtea` / `tea` / `xxtea` | `xtea` | 算法。`xtea`（推荐，修复了 TEA 等效密钥弱点）、`tea` 原版、`xxtea` 整文件变长分组（Corrected Block TEA）。 |
| `mode` | `ECB` / `CBC` | `ECB` | 分组模式（仅 TEA/XTEA；XXTEA 忽略）。 |
| `rounds` | `32` / `64` | `32` | TEA/XTEA 轮数（标准 XTEA 为 32 轮，delta 0x9E3779B9 每轮累加；64 轮少量变体使用）。 |
| `keyDerivation` | 同 AES 的 9 种 | `raw` | `raw` 把输入直接当作 16 字节原始密钥；其余方式派生出 16 字节密钥。 |
| `endian` | `little` / `big` | `little` | 每个 32 位字按小端或大端解释（C 实现多为小端，Java/部分 .NET 实现用大端）。 |
| `ivHex` | 16 个 Hex 字符（8 字节） | `0000000000000000` | CBC 初始向量（仅 `mode=CBC`）；XTEA 分组为 8 字节，与 AES 的 16 字节 IV 不同。 |
| `padding` | `pkcs7` / `none` / `zero` | `pkcs7` | TEA/XTEA 的填充方式（XXTEA 忽略）。`pkcs7` 会校验填充，失败时提示密钥/轮数/模式/字节序/IV 可能不对；若原加密器不填充请改 `none`。 |
| `saltHex` | Hex，可空 | 空 | PBKDF2 盐值（仅 `pbkdf2-*` 使用）。 |
| `iterations` | 整数 | `1000` | PBKDF2 迭代次数。 |

- **输入**：16 字节密钥（密钥材料 + 格式；口令类请配合派生方式）。
- **适用**：硬编码 128 位密钥的 TEA/XTEA/XXTEA 锁文件器与早期勒索变种（部分 Petya 系、自制工具）。
- **提示**：密文长度必须是 8 字节（TEA/XTEA）或 4 字节（XXTEA，且 ≥ 8 字节）的倍数；若解出结果是明文但开头多出几个字节，多为字节序（`endian=big`）或 IV 取错。

---

## 三、密钥恢复引擎参数详解（3 个）

密钥恢复引擎的输入是「材料文件」（内存转储、被 RSA 加密的密钥块、任意待扫描文件），输出是候选密钥或提取到的私钥。页面上的「加密文件样本（验证候选密钥）」与「已知明文提示」被所有密钥恢复引擎共享。

### 1. `key-search` — 内存转储密钥搜索

| 参数 | 取值 | 默认 | 说明 |
| --- | --- | --- | --- |
| `keySizes` | 逗号分隔，仅允许 16/24/32 | `32,16,24` | 候选密钥长度（字节），按 `OrderByDescending` 依次尝试。 |
| `step` | `16` / `8` / `4` / `1` | `16` | 滑动步长（字节）。步长越小越慢但越不易漏掉未对齐的密钥。 |
| `algorithms` | `aes` / `aes,rc4` / `rc4` | `aes` | 尝试的算法：AES-ECB（单块试解）与 / 或 RC4。 |
| `cipherLayout` | `raw` / `iv-prefix` / `iv-suffix` | `raw` | 样本密文布局：`raw` 表示样本首块可直接用 ECB 解密（ECB 或 IV 全零的 CBC）；`iv-prefix` 表示样本前 16 字节是 CBC 的 IV；`iv-suffix`（v1.0.3 新增）表示样本**末尾** 16 字节是 CBC 的 IV。 |
| `startOffset` | 字节数 | `0` | 从材料文件的哪个偏移开始扫描。 |
| `maxScanMb` | 整数，`0` = 全部 | `64` | 最大扫描范围（MB），避免误选超大文件时耗时过久。 |

- **必要输入**：材料文件（≥16 字节，建议用进程 dump / 系统内存转储 / `hiberfil.sys`）；「加密文件样本」≥32 字节（建议 ≥64 字节，页面上取文件前 512 字节）。
- **判定逻辑**：滑窗取候选密钥 → 用样本试解 → 若提供了已知明文（提示文本或「已知明文样本」）则做**精确前缀比对**；否则用**强文件签名评分**（≥4 字节魔数、`ftyp`、高可信文本）。找到首个通过校验的密钥即返回，并填入「密钥 / 口令材料」（Hex）。
- **典型流程**：
  1. ③ 选 `key-search`，材料文件选内存转储；
  2. 「加密文件样本」选任一被加密文件；
  3. 若知道原文件开头（如已知是 PDF：`%PDF-1.7`），填到「已知明文提示」，命中率与速度都会明显提升；
  4. 恢复成功后自动切到 `aes-key`（若密钥长度为 16/24/32 字节），再执行「开始解密」。
- **提示**：现代勒索进程退出后会话密钥可能已被覆盖；优先使用加密期间或刚加密完的进程 dump。WannaCry 在 Win7/2008 上可用 WanaKiwi 走类似思路从内存恢复 RSA 私钥。

### 2. `rsa-unwrap` — RSA 私钥解包会话密钥

| 参数 | 取值 | 默认 | 说明 |
| --- | --- | --- | --- |
| `padding` | `auto` / `pkcs1` / `oaep-sha1` / `oaep-sha256` / `oaep-sha512` | `auto` | RSA 加密填充方式。v1.0.3 起默认 `auto`：依次尝试 PKCS#1 v1.5 → OAEP-SHA1 → OAEP-SHA256 → OAEP-SHA512，无需手动逐个试；也可指定单一填充。 |

- **必要输入**：
  - 材料文件：被 RSA 加密的会话密钥块（通常在加密文件头 / 尾，或 `PersonalID.txt` 等文件中）；
  - 「PEM 私钥」框：`-----BEGIN PRIVATE KEY-----`（PKCS#8）或 `-----BEGIN RSA PRIVATE KEY-----`（PKCS#1）文本，或十六进制 DER，或 **Base64 编码的 DER**（v1.0.3 新增；PKCS#8 / PKCS#1 自动识别）。
- **输出**：解出的对称密钥（Hex），并在结果框中显示填充方式、模数位数与密钥长度；随后切到 `aes-key` 或 `rc4-key` 批量解密。
- **适用场景**：勒索组织的私钥被公开 / 查获（如 TeslaCrypt 退场、部分 RaaS 密钥泄露事件、执法查获），或从内存转储中用 `pem-extract` 提取到了私钥。

### 3. `pem-extract` — PEM 私钥提取

无参数。

- **输入**：材料文件（内存转储 / `hiberfil.sys` / 任意可能含私钥的文件）。
- **输出**：从材料中提取出的第一个 `-----BEGIN ... PRIVATE KEY-----` 块，自动回填到「PEM 私钥」多行框，供随后使用 `rsa-unwrap`。
- **提示**：某些运行在内存中的勒索程序会保留明文 PKCS#8 私钥（Base64 PEM 文本）；先 `pem-extract` 再 `rsa-unwrap` 是“内存取证”路线的基本组合。

---

## 四、典型工作流速查

| 场景 | 步骤 |
| --- | --- |
| Xorist / 自制 XOR / ADD / SUB 锁 | ① `shortkey-bruteforce`（默认 `mode=auto`、`maxKeyLength=2`；不行再 `maxKeyLength=3`；旧 ID `xor-bruteforce` 仍可用）→ ⑤ 开始解密 |
| 已知固定 XOR/ADD/SUB 密钥 | ① `xor-keyed` + 选择 `mode`、`keyFormat`，在「密钥材料」填密钥 → 开始解密 |
| 拿到 ChaCha20 / XChaCha20 / Salsa20 密钥 | ① `stream-cipher-key`，`algorithm` 选算法，`nonceHex` 填 nonce（全零可留空），填 32 字节密钥 → 开始解密 |
| 拿到 TEA / XTEA / XXTEA 密钥 | ① `xtea-key`，选 `algorithm`、`mode`、`rounds`、`endian`，填 16 字节密钥（CBC 再填 `ivHex`）→ 开始解密 |
| HiddenTear 系开源勒索 | ① `aes-key`，`preset=hiddentear`，密钥格式选 utf8 填口令 → 开始解密 |
| 已知明文对（STOP 在线密钥 / 同密钥流） | ② 填已知明文样本与对应密文样本 → ① `keystream-recovery`（按需试 `add`/`sub`）→ 开始解密 |
| 拿到 AES 会话密钥（32/16 字节 Hex） | ① `aes-key`，密钥格式 hex，「密钥材料」填密钥；按家族特征设 `mode`、`ivSource` → 开始解密 |
| 拿到进程内存转储 | ③ `key-search` + 材料文件 + 加密样本（+ 已知明文提示；CBC 且 IV 在密文尾部时 `cipherLayout=iv-suffix`）→ 自动切到 `aes-key` → 开始解密 |
| 拿到 PEM 私钥与 RSA 密钥块 | ③ `rsa-unwrap`：材料选密钥块，「PEM 私钥」粘贴私钥（或 Base64 DER）→ 默认 `padding=auto` 自动尝试四种填充 → 自动填密钥 → `aes-key` 解密 |
| 内存里有私钥文本 | ③ `pem-extract` → 私钥回填 → 切到 `rsa-unwrap` 解包会话密钥 |
| 口令型加密器（HiddenTear 等） | ① `aes-key`：`keyDerivation` 试 `md5`/`sha256`/`pbkdf2-sha256`，密钥格式选 utf8，填口令 → 开始解密 |
| 可免费解密 / 部分可解家族 | 先看「勒索软件库」对应家族的推荐工具与链接，优先用官方免费解密器；内置引擎作为补充 |

---

## 五、安全约定

1. 解密输出**绝不覆盖**加密原件：默认写入独立目录（默认 `%USERPROFILE%\OpenUnlocker_Restored`）。
2. 输出文件名自动剥离特征库中已知的勒索扩展名；重名时追加 `.restored`、`.restored2`…
3. 「解密成功后删除加密文件」默认关闭；勾选后，凡引擎返回成功且已写出输出文件的条目都会删除对应加密原件（XOR 暴力破解等引擎的成功本身已包含文件签名校验；AES/RC4 等需人工确认结果无误）。请先备份或在验证少量样本后再使用。
4. 单个文件默认上限 1024 MB（`DecryptJob.MaxFileSizeMb`），超出则跳过并计入 Skipped。
5. 并行执行（`MaxDegreeOfParallelism > 1`）时，每个输入文件的目标路径在写出前已逐一确定，写出阶段加锁并二次检查重名，因此同名输入文件不会互相覆盖；结果列表仍按输入顺序返回。
6. 命令行 `ou scan --out report.md` / `report.json` 导出的报告与界面使用同一扫描结果（`ReportExporter`），Markdown 表格中的 `|` 会被转义，加密文件明细最多列出 500 行。
5. 任何批量操作前请先备份，并用 1–2 个样本文件验证参数。