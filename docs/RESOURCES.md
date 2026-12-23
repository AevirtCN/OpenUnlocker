# 参考资料索引（174 项）

本文件由 `docs/references/decryption-resources-174.csv` 自动生成，与《勒索软件解密方法整理——面向开源勒索解密工具开发的资料汇编》（`docs/references/ransomware-decryption-methods-2026-12.docx`）配套：正文按“解密所依赖的弱点类型”归纳方法，本索引给出全部 174 条资料的出处、要点与链接。

> 资料截至 2026 年 12 月，汇编自公开来源；链接可访问性与工具支持范围以原始页面为准。OpenUnlocker 只整理防御性恢复资料，不提供任何与勒索者联系或支付赎金的功能。

## 资料构成

| 资源类型 | 条数 | 主要内容 |
| --- | --- | --- |
| 官方项目与工具目录 | 18 | No More Ransom 中英文目录、ID Ransomware、Emsisoft / Avast / Kaspersky / Trend Micro / KISA / Norton 目录与说明文档 |
| 技术分析/解密原理与公告 | 60 | Avast、Bitdefender、Truesec、Check Point、KDDI、IONSEC、F6、Group-IB、Securelist、VMRay 等对 Akira、BianLian、Rhysida、DoNex、Hive、Black Basta、REvil、GandCrab、Shade、WannaCry、Qilin、Citrus、Weaxor、HScript 等的分析与公告 |
| 执法行动与政府指南 | 18 | Europol 与 LockBit、CISA/FBI 与 ESXiArgs、KISA 公告、日本警察厅 Phobos / 8base 解密器、国家计算机病毒应急处理中心预警及相关通报 |
| 学术论文与研究 | 20 | Hive 主密钥恢复、Rhysida 时间种子解密（arXiv / Computers & Security）、ESXi trailer 分析、KDDI Memento、三代家族加密机制对比、解密工具有效性实测、PayBreak、CryptoDrop、PRNG 钩子等 |
| 中文资料 | 16 | 360 SnowSoul、奇安信 Hakbit 与 WannaRen、腾讯 Stop 分析、FreeBuf 逆向实例、天融信 Conti、国家计算机病毒应急处理中心 “Sorry” 预警等 |
| 开源实现与代码资料 | 42 | White Phoenix、Black Basta Buster、akira-bruteforce、TSDecryptors、Phobos CUDA POC、WanaKiwi、INSITO、Memento、HScriptDec、JASS-Decryptor、unmicro 等 |
| 合计 | 174 | 完整条目见下表 |

## 官方项目与工具目录（18）

**1. No More Ransom 项目官网（多语言门户）**  
Europol EC3、荷兰警方、Kaspersky、McAfee 等 · 2016 · 多语言 · 关联：综合  
全球最主要的免费勒索软件解密门户，汇集 120+ 种解密方案，覆盖 150+ 勒索家族；提供 Crypto Sheriff 识别入口与各家族解密说明。  
<https://www.nomoreransom.org/>

**2. No More Ransom 解密工具目录（英文）**  
No More Ransom · 持续更新 · 英语 · 关联：综合  
按家族字母顺序列出全部解密工具（检索时页面含 180+ 家族/220+ 工具条目），每项含工具说明、下载链接、操作指南与制作方。  
<https://www.nomoreransom.org/en/decryption-tools.html>

**3. No More Ransom 解密工具目录（中文）**  
No More Ransom · 持续更新 · 中文 · 关联：综合  
官方中文版解密工具目录，可按家族逐项查看工具说明与下载。  
<https://www.nomoreransom.org/zh/decryption-tools.html>

**4. ID Ransomware 勒索软件识别平台**  
Michael Gillespie / MalwareHunterTeam · 持续更新 · 英语 · 关联：识别  
上传勒索信和/或加密文件样本即可识别家族（页面称可检测 1194 种勒索软件），并提示是否有可用解密工具。  
<https://id-ransomware.malwarehunterteam.com/>

**5. Emsisoft 勒索软件解密工具目录**  
Emsisoft · 持续更新 · 英语 · 关联：综合  
Emsisoft 免费解密工具总览，覆盖 80+ 家族（STOP/Djvu、Hive、Dharma、Phobos、Conti、BlackMatter 等），含各工具使用步骤。  
<https://www.emsisoft.com/en/ransomware-decryption-tools/>

**6. Emsisoft 博客：如何识别勒索感染并找到正确的解密工具**  
Emsisoft（Michael Gillespie 访谈） · 2016-12-17 · 英语 · 关联：识别  
介绍 ID Ransomware 的识别原理（勒索信文件名、邮箱/比特币地址、加密后缀、文件头特征），以及“先识别再找解密器”的标准流程。  
<https://www.emsisoft.com/en/blog/23758/how-to-identify-your-ransomware-infection-to-find-the-right-decrypter-tool/>

**7. Avast 免费勒索软件解密工具目录**  
Avast · 持续更新 · 英语 · 关联：综合  
Avast 免费解密工具总页（AES_NI、Alcatraz、AtomSilo、Babuk、BianLian、DoNex、GandCrab、Hive、Jigsaw、TeslaCrypt、Troldesh 等），含各家族感染特征与使用步骤。  
<https://www.avast.com/en-us/ransomware-decryption-tools>

**8. Avast 解密工具密钥库（decryptor-keys）**  
Avast · 持续更新 · 英语 · 关联：综合  
Avast 公开的解密器所用密钥/配置集合仓库，对应其多款官方免费解密工具。  
<https://github.com/avast/decryptor-keys>

**9. Kaspersky No Ransom 门户**  
Kaspersky · 2015 起 · 英语/多语言 · 关联：综合  
Kaspersky 解密工具中心（Rakhni、Xorist、Rannoh、Shade/Troldesh、Rector 等），与 No More Ransom 联动。  
<https://noransom.kaspersky.com/>

**10. Trend Micro Ransomware File Decryptor**  
Trend Micro · 持续更新 · 英语 · 关联：CrySiS、TeslaCrypt 等  
Trend Micro 免费勒索文件解密器下载与支持页面（支持 CrySiS、TeslaCrypt、LECHIFFRE 等家族）。  
<https://success.trendmicro.com/solution/1114221>

**11. KISA 勒索软件恢复工具资料室（韩文）**  
韩国互联网振兴院 KISA · 2022 起 · 韩语 · 关联：Hive v1-v4、Magniber 等  
KISA 免费分发勒索软件恢复工具与手册（如 Hive v1-v4 综合恢复工具、Magniber 解密工具），提供附件下载与使用说明。  
<https://seed.kisa.or.kr/kisa/Board/133/detailView.do>

**12. No More Ransom 示例文档：BianLian 解密器静态分析与使用步骤**  
No More Ransom / Avast · 2023 · 英语 · 关联：BianLian  
PDF 格式的解密器说明文档：说明解密器可恢复的变种、寻找原始/加密文件对、密钥口令爆破步骤与备份建议。  
<https://www.nomoreransom.org/uploads/Bianlian_Decryptor.pdf>

**13. No More Ransom 文档：DoNex 解密器使用手册**  
No More Ransom / Computest Sector 7 · 2024 · 英语 · 关联：DoNex / DarkRace / Muse  
DoNex/DarkRace/Muse 解密器使用手册：说明先清除恶意软件、需成对的加密/原始文件、进程不中断等注意事项。  
<https://www.nomoreransom.org/uploads/DoNex%20Ransomware%20Decryptor%20Usage%20Manual.pdf>

**14. No More Ransom 文档：Chaos/Solidbit 解密器用户手册**  
No More Ransom / Truesec · 2022-09-16 · 英语 · 关联：Chaos、Solidbit、Onyx、Yashma  
Truesec 提供的 Chaos 家族解密器手册，梳理 Chaos 衍生家族（Onyx、Yashma/AstraLocker、Solidbit 等）及 GPLv3 开源说明。  
<https://www.nomoreransom.org/uploads/UserManualSolidbitDecryptor.pdf>

**15. Check Point 勒索软件报告：Ransomware - What You Need To Know (PDF)**  
Check Point · 2016-07 · 英语 · 关联：综合/社区资源  
报告中的“社区力量”部分介绍 ID-Ransomware、厂商解密工具，以及由 Mosh/MalwareMustDie 发起、社区维护的勒索家族—解密工具对照表。  
<https://blog.checkpoint.com/wp-content/uploads/2016/07/Ransomware_Report_160729.pdf>

**16. ProPublica：The Ransomware Superhero of Normal, Illinois**  
ProPublica · 2019-10-28 · 英语 · 关联：识别/生态  
深度报道 ID Ransomware 创建者 Michael Gillespie 及其与执法机构协作识别勒索家族、帮助受害者的经过。  
<https://www.propublica.org/article/the-ransomware-superhero-of-normal-illinois>

**17. MalwareIntel 指南：NoMoreRansom 与免费解密工具（2026）**  
MalwareIntel · 2026-05-21 · 西班牙语 · 关联：综合/流程  
西语实操指南：先用 ID Ransomware 识别，再在 No More Ransom 检索；并汇总手工识别线索（加密后缀、勒索信名、文件头）。  
<https://malwareintel.es/blog/ransomware/decryption-tools-nomoreransom/>

**18. Save My Disk 指南：用 ID Ransomware 识别勒索软件（2026）**  
Save My Disk · 2026-06-02 · 英语 · 关联：识别/取证  
详细取证式流程：在隔离设备上准备样本、提取加密小文件、计算哈希与首尾字节十六进制、上传识别。  
<https://www.save-my-disk.com/en/blog/identify-ransomware-id-ransomware>

## 技术分析/解密原理与公告（60）

**19. Avast：与 Cisco Talos、荷兰警方合作更新 Babuk 解密器（Tortilla 变种）**  
Avast Threat Labs · 2024-01-09 · 英语 · 关联：Babuk / Tortilla  
Babuk 源代码与 14 个 ECDH-25519 私钥泄漏；Tortilla 变种沿用同一加密方案且对全部受害者使用同一私钥，因此可从滥用源码扩展解密器。  
<https://decoded.avast.io/threatresearch/avast-updates-babuk-ransomware-decryptor-in-cooperation-with-cisco-talos-and-dutch-police/>

**20. Avast：Decrypted - BianLian Ransomware**  
Avast Threat Labs · 2023-01-16 · 英语 · 关联：BianLian  
发布免费解密器及完整使用流程：需要一对原始/加密文件，工具枚举已知 BianLian 口令完成密钥恢复，并可选备份加密文件。  
<https://decoded.avast.io/threatresearch/decrypted-bianlian-ransomware/>

**21. Avast：Decrypted - DoNex Ransomware and its Predecessors**  
Avast Threat Labs · 2024-07 · 英语 · 关联：DoNex / DarkRace / Muse  
披露 DoNex 密码学方案缺陷；ChaCha20 文件密钥经 RSA-4096 封装附于文件尾，>1MB 文件使用间歇加密；与执法部门私下分发数月后公开。  
<https://decoded.avast.io/threatresearch/decrypted-donex-ransomware-and-its-predecessors/>

**22. Avast：Decrypted - Rhysida Ransomware**  
Avast / Gen Digital · 2024-02-13 · 英语 · 关联：Rhysida  
介绍国民大学/KISA 公开的 Rhysida Windows 解密器原理（时间种子 PRNG），Avast 随后将其整合进自有解密器并说明受支持变种与使用步骤。  
<https://www.gendigital.com/blog/insights/research/decrypted-rhysida-ransomware>

**23. Avast：Decrypted - Akira Ransomware**  
Avast / Gen Digital · 2023-06-29 · 英语 · 关联：Akira（早期版本）  
早期 Akira 对全部文件复用同一 ChaCha20 密钥流，形成密钥重用漏洞；Avast 据此发布解密器（数日后攻击者修补并改版）。  
<https://www.gendigital.com/blog/insights/research/decrypted-akira-ransomware>

**24. BleepingComputer：Avast 发布 BianLian 免费解密器**  
BleepingComputer · 2023-01-16 · 英语 · 关联：BianLian  
新闻报道：解密器为独立可执行文件，支持拖入文件对、遍历已知口令；新版变种需到硬盘上寻找勒索二进制获取参数。  
<https://www.bleepingcomputer.com/news/security/avast-releases-free-bianlian-ransomware-decryptor/>

**25. BleepingComputer：Avast 发布 DoNex 及历史变种解密器**  
BleepingComputer · 2024-07-08 · 英语 · 关联：DoNex / DarkRace / Muse（含伪装 LockBit 3.0 变种）  
Avast 发现 DoNex 加密方案缺陷并于 2024-03 起私下帮助受害者；漏洞在 Recon 2024 公开后解密器公开，说明其间歇加密与文件对机制。  
<https://www.bleepingcomputer.com/news/security/avast-releases-free-decryptor-for-donex-ransomware-and-past-variants/>

**26. BleepingComputer：New ransomware decryptor recovers data from partially encrypted files（White Phoenix）**  
BleepingComputer · 2023-05-10 · 英语 · 关联：BlackCat/ALPHV、Play、Qilin、BianLian、DarkBit 等间歇加密家族  
CyberArk 的 White Phoenix 针对“间歇加密”只加密文件部分块的特点：拼接未加密块、逆转 hex/CMAP 混淆，恢复 PDF、ZIP 系 Office 文档。  
<https://www.bleepingcomputer.com/news/security/new-ransomware-decryptor-recovers-data-from-partially-encrypted-files/amp/>

**27. BleepingComputer：Online ransomware decryptor helps recover partially encrypted files（White Phoenix 在线版）**  
BleepingComputer · 2024-01-30 · 英语 · 关联：间歇加密家族  
White Phoenix 在线版上线，支持 PDF/Word/Excel/PPT/ZIP、10MB 上限；大文件与虚拟机需用 GitHub 版本。  
<https://www.bleepingcomputer.com/news/security/online-ransomware-decryptor-helps-recover-partially-encrypted-files/>

**28. BleepingComputer：The Week in Ransomware - Secret decryptors（Black Basta Buster）**  
BleepingComputer · 2024-01-05 · 英语 · 关联：Black Basta  
汇总 SRLabs 发布的 Black Basta Buster：利用 64 字节 XChaCha20 密钥流复用的缺陷，2022-11 至 2023-12 中旬的加密文件可恢复（<5000 字节无法恢复）。  
<https://www.bleepingcomputer.com/news/security/the-week-in-ransomware-january-5th-2024-secret-decryptors/>

**29. Integrity360：Threat Intel Roundup（Black Basta 漏洞解读）**  
Integrity360 · 2024-01 · 英语 · 关联：Black Basta  
解释漏洞机理：零字节区段与 64 字节 keystream 异或后暴露密钥流；文件大小决定可恢复比例。  
<https://www.integrity360.com/en-us/resources/threat-intel-roundup/threat-intel-roundup-5-1-24-0>

**30. SempreUpdate：Black Basta Buster 技术说明（葡语）**  
SempreUpdate · 2024-01-02 · 葡萄牙语 · 关联：Black Basta  
说明 decryptauto.py 自动化恢复密钥流程、按文件逐个处理、可用 find 批量执行等细节。  
<https://sempreupdate.com.br/pesquisadores-criaram-descriptografador-que-explora-uma-falha-no-ransomware-black-basta-para-recuperar-arquivos/>

**31. Red Hot Cyber：White Phoenix 免费恢复间歇加密文件（意语）**  
Red Hot Cyber · 2023-05-12 · 意大利语 · 关联：ALPHV/BlackCat、Game、ESXiArgs、Qilin、BianLian、DarkBit  
列出 White Phoenix 适用家族，解释从 PDF 流对象、ZIP 包内未加密 XML 提取数据的恢复思路。  
<https://www.redhotcyber.com/post/white-phoenix-lo-strumento-gratuito-che-ripristina-i-file-cifrati-dal-ransomware/>

**32. SempreUpdate：White Phoenix 可部分恢复间歇加密文件（葡语）**  
SempreUpdate · 2023-11 · 葡萄牙语 · 关联：间歇加密家族  
解释“只加密部分块”为何带来恢复窗口，以及工具适用文件格式与限制。  
<https://sempreupdate.com.br/novo-descriptografador-do-ransomware-white-phoenix-permite-recuperacao-parcial-de-arquivos-criptografados/>

**33. BleepingComputer：Lorenz 解密器（Tesorion）**  
BleepingComputer · 2021-06-29 · 英语 · 关联：Lorenz  
Tesorion 基于加密实现缺陷（48 字节整数倍文件尾部丢失）与文件格式已知结构，恢复 Office/PDF/部分图片和视频；并非全密钥解密。  
<https://www.bleepingcomputer.com/news/security/lorenz-ransomware-decryptor-recovers-victims-files-for-free/>

**34. Truesec：Cracking the Chaos Ransomware Family**  
Truesec · 2022-12-12 · 英语 · 关联：Chaos / Onyx / Yashma / Solidbit  
深入 Chaos 家族内部实现（C#、System.Random 生成 20 字符口令、PBKDF2 1000 次固定盐、AES-256-CBC、RSA-1024），并开源解密器（GPLv3）。  
<https://www.truesec.com/hub/blog/chaos-ransomware>

**35. BleepingComputer：Onyx 勒索软件销毁文件而非加密**  
BleepingComputer · 2022-04-27 · 英语 · 关联：Onyx（Chaos 衍生）  
>2MB 文件被随机垃圾数据覆盖而非加密，即使付款也无法解密；说明分析家族变种时先确认“真加密”还是“擦除”。  
<https://www.bleepingcomputer.com/news/security/beware-onyx-ransomware-destroys-files-instead-of-encrypting-them/amp/>

**36. BleepingComputer：Hive 勒索团伙被 FBI 入侵、密钥被分发**  
BleepingComputer · 2023-01-26 · 英语 · 关联：Hive  
FBI 自 2022-07 起渗透 Hive 网络，向 300+ 正在被攻击受害者提供密钥，又向 1000+ 既往受害者分发密钥，避免约 1.3 亿美元赎金。  
<https://www.bleepingcomputer.com/news/security/hive-ransomware-disrupted-after-fbi-hacks-gangs-systems/>

**37. Bitdefender：韩国 KISA 发布 Hive 解密器**  
Bitdefender · 2022-07-01 · 英语 · 关联：Hive v1-v4  
介绍 KISA 工具覆盖 Hive v1-v4，以及韩国国民大学团队利用 Hive 自有加密算法缺陷恢复约 95% 主密钥、进而解密的研究背景。  
<https://www.bitdefender.com/en-us/blog/hotforsecurity/south-korean-cybersecurity-agency-released-free-decryptor-for-hive-ransomware-victims>

**38. Security Affairs：韩国机构发布 Hive 解密器**  
Security Affairs · 2022-06-30 · 英语 · 关联：Hive  
报道 KISA 发布 Hive 综合恢复工具及手册，说明其适用于 v1-v4 与使用前需清除恶意代码等注意事项。  
<https://securityaffairs.com/132770/cyber-crime/hive-ransomware-decryptor.html>

**39. BleepingComputer：Kaseya 的 REvil 通用解密密钥在黑客论坛泄露**  
BleepingComputer · 2021-08-11 · 英语 · 关联：REvil / Sodinokibi（Kaseya 攻击）  
验证论坛泄露的密钥是 Kaseya 攻击受害者的通用解密密钥，而非 REvil 全体运营主密钥，并给出密钥比对分析方法。  
<https://www.bleepingcomputer.com/news/security/kaseyas-universal-revil-decryption-key-leaked-on-a-hacking-forum/>

**40. Bitdefender：REvil/Sodinokibi 免费通用解密器发布**  
Bitdefender · 2021-09-16 · 英语 · 关联：REvil / Sodinokibi  
Bitdefender 与执法伙伴合作发布通用解密器，可解 2021-07-13 前被 REvil 加密的受害者数据。  
<https://www.bitdefender.com/en-us/blog/labs/bitdefender-offers-free-universal-decryptor-for-revil-sodinokibi-ransomware/>

**41. Threatpost：REvil/Sodinokibi 通用解密密钥发布**  
Threatpost · 2021-09-16 · 英语 · 关联：REvil  
报道密钥来源为执法伙伴，并区分此前仅限 Kaseya 受害者的密钥与本次覆盖 7 月 13 日前全受害者的通用解密器。  
<https://threatpost.com/revil-sodinokibi-ransomware-universal-decryptor/169498/>

**42. TechRadar：Bitdefender 发布 REvil 主解密器**  
TechRadar · 2021-09-16 · 英语 · 关联：REvil  
补充报道“通用密钥可能源于运营者失误生成并发送给受害者”的说法。  
<https://www.techradar.com/news/bitdefender-releases-revil-master-decryptor>

**43. Privacy Ninja：REvil 通用主解密器面向既往受害者发布**  
Privacy Ninja · 2021-09-17 · 英语 · 关联：REvil  
整理 Bitdefender 说明：解密器可整机或按目录解密，并说明信息来源限制。  
<https://www.privacy.com.sg/cybersecurity/free-revil-ransomware-master-decrypter-released-for-past-victims/>

**44. BleepingComputer：FBI 发布 GandCrab 主解密密钥（v4、5、5.0.4、5.1、5.2）**  
BleepingComputer · 2019-07-16 · 英语 · 关联：GandCrab v4-5.2  
FBI Flash Alert 向 InfraGard 成员发布三组主密钥；任何人都可据此自行构建解密器，文中也说明需理解 GandCrab 各版本加密方式。  
<https://www.bleepingcomputer.com/news/security/fbi-releases-master-decryption-keys-for-gandcrab-ransomware/>

**45. Check Point Research：The GandCrab Ransomware Mindset**  
Check Point Research · 2018-03-13 · 英语 · 关联：GandCrab v1  
分析首个 GandCrab 解密器并非密码学破解，而是执法方控制其主服务器取得全部 RSA 私钥；并复盘其 RaaS 运营模式。  
<https://research.checkpoint.com/2018/gandcrab-ransomware-mindset/>

**46. Acronis：Evolution of GandCrab Ransomware**  
Acronis · 2018-08-17 · 英语 · 关联：GandCrab v1-v5  
复盘 GandCrab 版本演进与两次解密器来源（服务器被攻破、警方再度获取密钥），及各版本 RC4 等加密差异。  
<https://www.acronis.com/en/blog/posts/gandcrab/>

**47. BleepingComputer：Shade（Troldesh）关闭并公开 75 万+ 解密密钥**  
BleepingComputer · 2020-04-27 · 英语 · 关联：Shade / Troldesh / Encoder.858  
团伙在 GitHub 发布 5 个主密钥、75 万+ 受害者密钥、使用说明和解密程序；Kaspersky 已验证密钥有效。  
<https://www.bleepingcomputer.com/news/security/shade-ransomware-shuts-down-releases-750k-decryption-keys/>

**48. Malwarebytes：Troldesh 解密密钥公开报道**  
Malwarebytes Labs · 2020-04-28 · 英语 · 关联：Shade / Troldesh  
记录 Shade 团队公开声明原文，并说明 Kaspersky 将密钥纳入 ShadeDecryptor 与 No More Ransom 的后续。  
<https://www.malwarebytes.com/blog/news/2020/04/threat-actors-release-troldesh-decryption-keys>

**49. BleepingComputer：Akira Linux 解密器用 GPU 爆破密钥**  
BleepingComputer（经 TriaLabs 转载） · 2025-03-16 · 英语 · 关联：Akira（Linux 版）  
Yohanes Nugroho 利用 Akira 以纳秒级时间戳为种子生成每文件密钥的弱点，用 16 张 RTX 4090 约 10 小时爆破出密钥，成本约 1200 美元。  
<https://trialabs.info/2025/03/16/new-akira-ransomware-decryptor-cracks-encryptions-keys-using-gpus/>

**50. TechRadar：用 GPU 攻破 Akira Linux 加密器**  
TechRadar · 2025-03-17 · 英语 · 关联：Akira（Linux 版）  
解释密钥经 1500 轮 SHA-256 并由 RSA-4096 封装附于文件尾，需结合日志与文件元数据缩小时间戳范围后用云 GPU 暴力枚举。  
<https://www.techradar.com/pro/security/one-of-the-most-powerful-ransomware-hacks-around-has-been-cracked-using-some-serious-gpu-power>

**51. Undercode News：Akira GPU 解密细节**  
Undercode News · 2025-03-15 · 英语 · 关联：Akira（Linux 版）  
补充说明时间戳种子、1500 轮哈希、云 GPU 成本与“仅在备份副本上操作”的风险提示。  
<https://undercodenews.com/decrypting-akira-ransomware-researcher-uses-gpus-to-unlock-files-for-free/>

**52. Europol 页面：WannaCry 能否恢复及 WanaKiwi 使用说明**  
Europol · 2017 · 英语 · 关联：WannaCry  
官方说明 WannaCry 解密总体不可行，但未重启、XP-7 系统可用 WanaKiwi 从内存恢复质数重建密钥；并给出备份、影子副本等恢复选项。  
<https://www.europol.europa.eu/wannacry-ransomware>

**53. ThreatDown（Malwarebytes）：WannaCry 的 WanaKiwi 解决方案**  
Malwarebytes / ThreatDown · 2017-05-18 · 英语 · 关联：WannaCry  
说明 WanaKiwi 仅适用于未重启且未结束勒索进程的 XP/2003/Vista/2008/2008 R2/Win7 系统，并给出进程 PID 用法。  
<https://www.threatdown.com/blog/wannadecrypt-your-files-the-wannacry-solution-for-some/>

**54. bit-tech：Wanakiwi 可跨 Windows 版本解密 WannaCry**  
bit-tech · 2017-05-22 · 英语 · 关联：WannaCry  
讲述从 Wannakey（仅 XP）到 Delpy/Suiche 的 wanakiwi（集成 wanadecrypt 自动恢复密钥并解密）的演进及“重启即失效”限制。  
<https://bit-tech.net/news/tech/software/wanakiwi-decrypts-wannacry/1/>

**55. IBM X-Force Exchange：WCry2 勒索爆发合集（含 wanakiwi 原理）**  
IBM X-Force · 2017-05-30 · 英语 · 关联：WannaCry  
安全厂商通告：利用 Windows 加密 API 在内存残留素数的缺陷恢复私钥；仅未重启机器适用。  
<https://exchange.xforce.ibmcloud.com/collection/WCry2-Ransomware-Outbreak-8b186bc4459380a5606c322ee20c7729>

**56. TVN/An toàn thông tin：Black Basta Buster 说明（越南语）**  
Tạp chí An toàn thông tin · 2024-01-15 · 越南语 · 关联：Black Basta  
翻译报道 SRLabs 的 Python 脚本解密器、keystream 复用原理及各文件大小区间的恢复比例。  
<https://antoanthongtin.vn/tin/bo-giai-ma-moi-co-kha-nang-khoi-phuc-tep-tin-bi-ma-hoa-boi-ma-doc-tong-tien-black-basta>

**57. GIGAZINE：Avast 发布 DoNex 及亚种解密工具（日语）**  
GIGAZINE · 2024-07-09 · 日语 · 关联：DoNex / Muse / DarkRace  
日文报道，梳理 Muse→伪装 LockBit 3.0→DarkRace→DoNex 的更名链条并给出官方博客链接。  
<https://gigazine.net/news/20240709-avast-releases-free-decryptor-donex-ransomware/>

**58. Ransomware.mx：BianLian 恢复指南（西语）**  
ransomware.mx · 2026-10-11 · 西班牙语 · 关联：BianLian  
汇总 BianLian 加密扩展名、Avast 解密器使用流程与“先备份、小样本验证、逐步处理”的通用解密操作规范。  
<https://ransomware.mx/guias/bianlian/>

**59. PCrisk：Lorenz 勒索软件指南（意大利语，含缺陷分析）**  
PCrisk · 2023-02-17 · 意大利语 · 关联：Lorenz  
说明 Lorenz 的 .Lorenz.sz40 扩展名、勒索信文件名与“部分文件被加密 bug 损坏无法恢复”的背景。  
<https://www.pcrisk.it/guide-per-la-rimozione/11816-lorenz-ransomware>

**146. 日本警察厅推出 Phobos 勒索软件免费解密器**  
BleepingComputer · 2025-07-18 · 英语 · 关联：Phobos / 8base  
报道日本警察厅发布 Phobos 解密器：受害者可免费恢复文件，工具同时适用于与 Phobos 关联的 8base；说明获取方式与使用注意事项。  
<https://www.bleepingcomputer.com/news/security/new-phobos-ransomware-decryptor-lets-victims-recover-files-for-free/>

**147. Phobos 勒索软件恢复方案汇总（2026）**  
Gridinsoft · 2026-12-21 · 英语 · 关联：Phobos  
汇总 Phobos 的恢复选项：日本警察厅 PhDec 解密器（ZIP，附英文 PDF 指南）、Emsisoft 等厂商工具，以及备份、卷影副本等替代路径。  
<https://blog.gridinsoft.com/phobos-ransomware-recovery/>

**148. 韩国研究团队破解 Rhysida 并公开 Windows 解密工具**  
IT Brew · 2024-02-23 · 英语 · 关联：Rhysida  
报道国民大学（Kookmin University）与 KISA 团队分析出 Rhysida 的 PRNG 弱点并公开 Windows 解密工具，补充漏洞成因与业界评价。  
<https://www.itbrew.com/stories/2024/02/23/korean-researchers-crack-open-rhysida-ransomware-release-decryption-tool>

**152. Decrypted: Rhysida ransomware**  
Gen Digital（Avast） · 2024-02-13 · 英语 · 关联：Rhysida  
介绍国民大学/KISA 公开的 Rhysida Windows 解密器原理（时间种子 PRNG），Avast 随后将其整合进自有解密器；适用范围仅限 Windows 加密器。  
<https://www.gendigital.com/blog/insights/research/decrypted-rhysida-ransomware>

**153. Rhysida ransomware decryptor publicly released**  
SC Media · 2024-02 · 英语 · 关联：Rhysida  
报道 Rhysida Windows 解密器公开：利用 CSPRNG 时间种子漏洞，受害者可免费恢复文件；提醒 ESXi 版本不在覆盖范围内。  
<https://www.scmagazine.com/news/rhysida-ransomware-decryptor-publicly-released>

**154. Free Rhysida ransomware decryptor for Windows exploits RNG flaw**  
BleepingComputer · 2024-02-12 · 英语 · 关联：Rhysida  
拆解 Rhysida 的 RNG 缺陷与解密工具用法，指出只适用于 Windows 版、不覆盖 ESXi 与 PowerShell 变种（Fabian Wosar 评论）。  
<https://www.bleepingcomputer.com/news/security/free-rhysida-ransomware-decryptor-for-windows-exploits-rng-flaw/>

**155. Rhysida ransomware decryptor released**  
Help Net Security · 2024-02-12 · 英语 · 关联：Rhysida  
报道解密器发布与获取方式，说明其由国民大学与 KISA 合作开发。  
<https://www.helpnetsecurity.com/2024/02/12/rhysida-ransomware-decryptor/>

**157. INSITO: Rhysida ESXi recovery tool**  
IONSEC · 2026-11-07 · 英语 · 关联：Rhysida（ESXi）  
官方博客：说明 ESXi 变种加密流程（ChaCha20 生成器 + AES-256-CTR）、0x40C 字节 trailer 结构（RSA-4096-OAEP 密钥、IV、len、type、OAEP label）与校验方法，以及使用限制（仅公开 ESXi 版本，>1 MiB 文件未验证）。  
<https://www.ionsec.io/resources/insito-rhysida-esxi-recovery/>

**159. Linux 向けランサムウエア対策ツール「Memento」を OSS 公開**  
KDDI 総合研究所 · 2026-10-16 · 日语 · 关联：Qilin / Babuk / DragonForce / Prince  
发布公告：事前记录攻击期间的随机数请求、事后离线重建密钥。模拟验证：Qilin 100 文件 0.36 h、500 文件 45 h 且 100% 恢复；Babuk 需先转储进程内存提取公钥（准确率 >99.9%），100 文件 11 h、500 文件 54 h。相关论文将在 CSS2026 发表。  
<https://www.kddi-research.jp/topics/2026/101601.html>

**160. F6 发布 HScript 勒索软件免费解密器**  
F6 · 2026-12-01 · 俄语 · 关联：HScript  
F6 官方公告：免费发布 HScript 解密器（HScriptDec）；此前 F6 也曾为 Phobos、Hive 等家族提供解密工具。  
<https://www.f6.ru/media-center/press-releases/decryptor-hscript/>

**164. Breaking Akira's Clock: Recovering Files Without the Ransom Key**  
shaddy43 · 2026-10-23 · 英语 · 关联：Akira  
逆向新款 Akira 品牌 Windows 加密器：每个文件密钥仅以机器 uptime 计数器（十进制字符串）作为 Yarrow-256 种子，把“猜 128 位密钥”变成“猜毫秒级加密时刻”；盲测 4/4 真实文件字节级恢复（单文件约 30 分钟，个别需第二轮 21 分钟），重启或时间窗口过大会失效。  
<https://shaddy43.com/MalwareAnalysisSeries/Akira/>

**165. The State of Ransomware Q3 2026**  
Check Point Research · 2026-11 · 英语 · 关联：Qilin、The Gentlemen、INC、DeadLock、Akira、Krybit、SafePay、Storm、DragonForce、Clop  
2026 Q3 共 2,830 名受害者创纪录：Qilin 以 366 家（13%）居首，The Gentlemen 339（12%），INC 109（4%），DeadLock/Krybit/Akira 等随后；支付率低于 25%。  
<https://research.checkpoint.com/2026/the-state-of-ransomware-q3-2026/>

**166. Check Point 报告：2026 Q3 勒索攻击创新高、生态碎片化**  
Help Net Security · 2026-11-24 · 英语 · 关联：同上  
对 Check Point Q3 2026 报告的解读：Qilin 与 The Gentlemen 并居首位，勒索生态碎片化，付费率持续走低。  
<https://www.helpnetsecurity.com/2026/11/24/check-point-ransomware-attacks-q3-2026-report/>

**167. BlackFog Q3 2026 Ransomware Report**  
BlackFog · 2026-12 · 英语 · 关联：The Gentlemen / Qilin  
报告指出 The Gentlemen 与 Qilin 同为 2026 Q3 最活跃团伙，并给出数据外泄与勒索趋势统计。  
<https://www.blackfog.com/blackfog-q3-2026-ransomware-report-press-release/>

**169. Inside Qilin ransomware: ESXi attacks, affiliate networks and double extortion**  
Acronis Threat Research Unit · 2026 · 英语 · 关联：Qilin  
拆解 Qilin 的 ESXi 加密器、附属团伙网络与双重勒索流程，说明其为何没有公开免费解密器。  
<https://www.acronis.com/en/tru/posts/inside-qilin-ransomware-esxi-attacks-affiliate-networks-and-double-extortion/>

**170. Citrus Ransomware: TTPs and links to Toy Ghouls**  
Securelist（Kaspersky） · 2026-11-11 · 英语 · 关联：Citrus / Sn00py  
首个公开分析：Go 编写，RSA-2048 + ChaCha20，扩展名 .citrus，由 RaaS 团伙 Sn00py 运营，不加密系统文件。  
<https://securelist.com/citrus-ransomware/121879/>

**171. Weaxor ransomware victims have a second problem: stolen passwords**  
VMRay · 2026-12-18 · 英语 · 关联：Weaxor（Mallox 系）  
分析 Weaxor（.weax，Mallox 系）：经 NemesIIS（CVE-2026-142748）打入 IIS 服务，加密同时先窃取凭据。  
<https://www.vmray.com/nemesiis-ransomware-victims-have-a-second-problem-stolen-passwords/>

**172. Ransomware debris: an analysis of the RansomHub operation**  
Group-IB · 2025-04-30 · 英语 · 关联：RansomHub  
RansomHub 于 2025-04-01 停止运营后的残局分析：附属团伙流向 Qilin 等 RaaS，并总结其运营模式。  
<https://www.group-ib.com/blog/ransomware-debris/>

**173. Free ransomware decryption tools（2026 更新）**  
Norton / Gen Digital · 2026 · 英语 · 关联：BianLian、Conti、DoNex、Fonix、FunkSec、HermeticRansom、HomuWitch、Jigsaw、MafiaWare666、Mallox、Midnight、Prometheus、Rhysida、TargetCompany  
汇总 Gen Digital（Avast/Norton）发布的 37 款免费解密器对应的主要家族与使用入口。  
<https://us.norton.com/blog/malware/ransomware-decryption-tools>

## 执法行动与政府指南（18）

**60. Europol：执法部门重创全球最大勒索行动 LockBit（含解密工具说明）**  
Europol · 2024-02-20 · 英语 · 关联：LockBit 3.0 / Operation Cronos  
宣布 10 国联合行动拿下 LockBit 基础设施；日本警察、英国 NCA、FBI 联合开发的解密工具已在 No More Ransom 免费发布（37 种语言）。  
<https://www.europol.europa.eu/node/5666>

**61. Europol：LockBit power cut（后续逮捕与解密提示）**  
Europol · 2024-10-01 · 英语 · 关联：LockBit  
2024-10 新一批逮捕与制裁通报，重申 No More Ransom 上针对 LockBit 的解密工具与门户用户规模（600 万+ 受害者）。  
<https://www.europol.europa.eu/media-press/newsroom/news/lockbit-power-cut-four-new-arrests-and-financial-sanctions-against-affiliates>

**62. Europol/Eurojust：Common Challenges in Cybercrime 2024（PDF）**  
Europol & Eurojust · 2024 · 英语 · 关联：综合/No More Ransom  
年度报告，含 Operation Cronos 与 No More Ransom 项目介绍（由荷兰警方、Europol EC3、Kaspersky、McAfee 发起）。  
<https://www.europol.europa.eu/cms/sites/default/files/documents/Common_Challenges_in_Cybercrime_2024.pdf>

**63. Europol 播客#6 文字稿：Ransomware - Your money or your files!（PDF）**  
Europol · 2021 · 英语 · 关联：综合/解密协作  
Bitdefender 等参与者讲述拿到执法机构提供密钥后快速制作解密器、在 No More Ransom 发布并帮助上千组织的实操经验。  
<https://www.europol.europa.eu/cms/sites/default/files/documents/Transcript_Europol_Podcast%236_Ransomware.pdf>

**64. Kaspersky 新闻稿：免费解密工具下载超 36 万次**  
Kaspersky · 2024-01-15 · 英语 · 关联：综合/No Ransom  
总结 No Ransom 门户与 No More Ransom 的合作成果：工具覆盖 39 个家族、下载 36 万+、No More Ransom 累计帮助近 200 万受害者。  
<https://m.kaspersky.co.uk/about/press-releases/kasperskys-free-decryption-tools-reach-360000-downloads-aiding-victims-in-ransomware-data-recovery>

**65. IC3/CISA/FBI 联合通告：ESXiArgs Ransomware Virtual Machine Recovery Guidance（PDF）**  
CISA & FBI · 2023-02-08 · 英语 · 关联：ESXiArgs  
官方恢复指南：发布 github.com/cisagov/ESXiArgs-Recover 脚本，说明 ESXiArgs 仅加密配置文件、可据此重建与恢复虚拟机。  
<https://www.ic3.gov/media/news/2023/230208.pdf>

**66. CISA 通告：CISA 与 FBI 发布 ESXiArgs 恢复指南**  
CISA · 2023-02-07 · 英语 · 关联：ESXiArgs  
CISA 官方通告页，指向恢复脚本与联合网络安全通告。  
<https://www.cisa.gov/uscert/ncas/current-activity/2023/02/07/cisa-releases-esxiargs-ransomware-recovery-script>

**67. VMware：ESXiArgs Questions & Answers**  
VMware · 2023-02-16 · 英语 · 关联：ESXiArgs  
厂商问答：确认 CISA 恢复脚本与 VMware 合作开发、不受官方支持但可通过 GitHub issue 反馈。  
<https://core.vmware.com/esxiargs-questions-answers>

**68. 韩国政策简报：科技部与 KISA 开发分发勒索软件恢复工具**  
韩国科学技术信息通信部 / KISA · 2022-03-23 · 韩语 · 关联：Hive v1  
官方新闻：说明 Hive v1 恢复工具发布计划，以及通过 118 热线/보호나라 报案的受害处置路径。  
<https://m.korea.kr/news/policyNewsView.do?newsId=148900073>

**69. Hive 官方版使用手册（英文，PDF 镜像）**  
KISA · 2022-10 · 英语 · 关联：Hive v1-v4  
Hive 综合解密工具英文手册：先清除恶意代码、按目录准备加密密钥文件/感染文件/原始文件、注意版本 2 的扩展限制与中断不可恢复。  
<http://arttu.artno.cn/kyqh/2022/10/20221026092626666.pdf>

**70. Ankura CTIX：Hive 被查封、解密密钥发放简报**  
Ankura Consulting · 2023-01-27 · 英语 · 关联：Hive  
威胁情报简报：FBI 自 2022-07 渗透 Hive，发放 1000+ 密钥，避免约 1.3 亿美元赎金。  
<https://ankura.com/insights/ankura-ctix-flash-update-january-27-2023>

**71. PCrisk：FBI 与 Europol 挫败 Hive 行动**  
PCrisk · 2023-01-31 · 英语 · 关联：Hive  
梳理 Hive 针对 80 国 1500+ 受害者、FBI 获取网络访问与密钥、多国执法查封服务器的完整经过。  
<https://www.pcrisk.com/internet-threat-news/25889-hive-ransomware-operations-thwarted-by-fbi-and-europol>

**72. 360CERT 周报（2024-01-08）：Babuk/Tortilla 与 Black Basta Buster 解密动态**  
360CERT · 2024-01-15 · 中文 · 关联：Babuk、Black Basta  
中文周报，摘录 Cisco Talos 的 Tortilla 解密工具、SRLabs 的 Black Basta Buster 与相关报道链接。  
<https://cert.360.cn/warning/detail?id=65a4eca8c09f255b91b17c6f>

**73. 360CERT 周报（02.06-02.12）：CISA 发布 ESXiArgs 恢复脚本**  
360CERT · 2023-02-13 · 中文 · 关联：ESXiArgs  
中文周报，概述 ESXiArgs 与 CVE-2021-21974，以及 CISA 恢复脚本的原理与使用前提。  
<https://cert.360.cn/warning/detail?id=0324eee68ff0eb42d31d06c2ba6376fe>

**74. 绿盟科技：ESXiArgs 勒索事件分析与处置手册（PDF）**  
绿盟威胁情报中心 NSFOCUS · 2023-02-12 · 中文 · 关联：ESXiArgs  
中文处置手册：事件时间线、加密机制与“重建配置文件”恢复思路，含 CISA 恢复脚本使用说明。  
<https://nti.nsfocus.com/api/v2/report/pdf/?file=ESXiArgs_Blackmail_Incident_Analysis_And_Handling_Manual_20230216.pdf>

**75. GIGAZINE：CISA 公开 ESXiArgs 免费恢复工具（日语）**  
GIGAZINE · 2023-02-09 · 日语 · 关联：ESXiArgs  
日文报道 CISA 在 GitHub 发布恢复工具及全球 3800+ 台服务器受害的背景。  
<https://gigazine.net/news/20230209-esxiargs-recover-ransomware-cisa/>

**76. Threatpost：学术界构建早期预警勒索检测系统 CryptoDrop**  
Threatpost · 2016-07-14 · 英语 · 关联：CryptoDrop/CryptoLock  
报道 CryptoDrop 基于文件写入熵变化与行为指标实时拦截加密，中位仅损失 10 个文件。  
<https://threatpost.com/academics-build-early-warning-ransomware-detection-system/119288/>

**145. 日本警察厅发布 Phobos / 8base 解密工具**  
日本警察厅（NPA）网络安全对策课 · 2025-07-18 · 日语/英语 · 关联：Phobos / 8base  
日本警察厅开发并免费公开的 Phobos / 8base 解密器（PhDec），附英文使用指南；同期上线 No More Ransom（Tool made by Japanese Police）。浏览器可能将其误报为恶意程序，应从官方渠道获取。  
<https://www.npa.go.jp/bureau/cyber/countermeasures/ransom/phobos.html>

## 学术论文与研究（20）

**77. A Method for Decrypting Data Infected with Hive Ransomware（arXiv:2202.08477）**  
Giyoon Kim 等（국민대） · 2022-02 · 英语 · 关联：Hive v1-v3  
Hive 从 10MiB 主密钥截取两段密钥流循环异或生成 EKS；利用已知原文或已知文件签名建立异或方程组，无需 RSA 私钥恢复 95% 主密钥。  
<https://arxiv.org/pdf/2202.08477v1>

**78. Trends in Ransomware Attacks: Infiltration and Encryption Mechanisms of LockBit, Hive, and Akira（PDF）**  
Semantic Scholar（学术预印本） · 2025 · 英语 · 关联：LockBit 2.0/3.0、Hive（Go→Rust 改版）、Akira  
系统比较三代主流家族的密钥生成与文件加密演进：Hive 改版引入 XChaCha20-Poly1305 与 ECDH 阻断异或方程；Akira 修复密钥流复用后又用高精度计时器多次调用阻断时间戳爆破。  
<https://pdfs.semanticscholar.org/d6e4/131b483f97e4d80481cbea4e6f16f21b607d.pdf>

**79. On the Effectiveness of Ransomware Decryption Tools（Computers & Security, 2021）**  
Burak Filiz, Budi Arief, Orcun Cetin, Julio Hernandez-Castro · 2021-12 · 英语 · 关联：解密工具评测  
对 11 家厂商 78 个工具、61 个样本实测：仅 55% 工具能完整恢复文件，41% 完全无效；讨论现有解密器可靠性与改进方向。  
<https://www.cs.kent.ac.uk/people/staff/ba284/home/Papers/CoSe2021-AAM.pdf>

**80. On the Effectiveness of Ransomware Decryption Tools（DOI 正式版）**  
Elsevier Computers & Security, Vol.111 · 2021-12 · 英语 · 关联：解密工具评测  
期刊正式版 DOI：10.1016/j.cose.2021.102469。  
<https://doi.org/10.1016/j.cose.2021.102469>

**81. Intercepting Entropy: Hooking PRNG to Recover Ransomware Encryption Keys（Virus Bulletin 2025 论文 PDF）**  
Virus Bulletin 会议 · 2025 · 英语 · 关联：PRNG 钩子/通用密钥恢复  
通过钩住 PRNG 操作把种子存入安全存储，检测到攻击后由其重建对称密钥；针对 ChaCha8+ECDH 新家族（Migo 等）给出 POC。  
<https://www.virusbulletin.com/uploads/pdf/conference/vb2025/papers/Intercepting-entropy-hooking-PRNG-to-recover-ransomware-encryption-keys.pdf>

**82. CryptoLock (and Drop It): Stopping Ransomware Attacks on User Data（CryptoDrop，PDF）**  
Nolen Scaife, Henry Carter, Patrick Traynor, Kevin Butler（IEEE ICDCS 2016） · 2016-06-27 · 英语 · 关联：实时检测/减少损失  
基于文件系统过滤驱动的实时行为检测（读写熵差、文件类型更改、删除计数），在加密早期暂停进程，限制可损失数据量。  
<https://www.cise.ufl.edu/%7Etraynor/papers/scaife-icdcs16.pdf>

**83. CryptoLock (and Drop It) 论文页（Semantic Scholar）**  
Semantic Scholar · 2016 · 英语 · 关联：CryptoDrop  
含 DOI 10.1109/ICDCS.2016.46 与摘要、图表列表。  
<https://www.semanticscholar.org/paper/CryptoLock-(and-Drop-It)%3A-Stopping-Ransomware-on-Scaife-Carter/6bd33530e5dcd90f367748bf88ba1ff337b7caf4>

**84. PayBreak: Defense Against Cryptographic Ransomware（AsiaCCS 2017，DOI）**  
Eugene Kolodenker, William Koch, Gianluca Stringhini, Manuel Egele · 2017-04 · 英语 · 关联：密钥托管/钩子  
在加密 API 调用处钩住会话密钥并用用户公钥加密存入只追加保险库；感染后用离线私钥恢复会话密钥解密，实测覆盖 20 家族中 12 个可完全恢复。  
<https://doi.org/10.1145/3052973.3053035>

**85. Towards Data Resilience: The Analytical Case of Crypto Ransomware Data Recovery Techniques（镜像 PDF）**  
A. Zimba 等 · 2018 · 英语 · 关联：数据恢复方法学  
从攻击结构、删除方式、卷影副本删除等角度分析可恢复性，强调“恢复可能性取决于恶意软件实现缺陷”。  
<http://www.shturl.cc/55e5ec7685a17aa6d30aa4114379a8a2>

**86. Ransomware data recovery techniques（镜像 PDF）**  
学术预印本 · 2021 · 英语 · 关联：密码分析方法  
提出尽量少用静态/动态分析、以密码分析为核心的恢复流程（识别编码、压缩、频率分析、弱密码算法利用及三个案例）。  
<http://www.shturl.cc/9d4a570dcf9ee7a6b64108f5ae6871ce>

**87. Crypto-Ransomware and Their Defenses: In-depth Behavioral Characterization...（arXiv HTML）**  
arXiv · 2023 · 英语 · 关联：防御综述  
对加密勒索及其防御（含密钥备份/恢复类方案）的行为刻画与可部署性讨论，含对 PayBreak 等工作的回顾。  
<https://arxiv.org/html/2306.02270>

**88. Ransomware Mitigation in the Modern Era: A Comprehensive Review（ACM CSUR）**  
ACM Computing Surveys · 2021 · 英语 · 关联：综述  
系统性综述勒索缓解与恢复技术（含解密工具评估、检测、密钥托管方向）。  
<https://dl.acm.org/doi/fullHtml/10.1145/3479393>

**89. KRRecover: An Auto-Recovery Tool for Android Ransomware（Symmetry 2021，PDF）**  
Semantic Scholar · 2021 · 英语 · 关联：Android 自动恢复  
监测 Android 加密 API/进程并在运行时保存密钥、定位并解密被加密文件。  
<https://pdfs.semanticscholar.org/96c3/6828e76ff2b63ae81a5909ae17e375cce0f7.pdf>

**90. The Technical Landscape of Ransomware: Threat Models and Defense Models（PDF）**  
Zenodo · 2023 · 英语 · 关联：威胁与防御建模  
系统化梳理勒索攻击与恢复模型（含备份篡改型攻击、可逆性要求等）。  
<https://zenodo.org/records/8140464/files/2023-Ransomware-Landscape.pdf>

**91. Security Now! #859 文字稿：Hive 解密论文解读（PDF）**  
Steve Gibson / GRC · 2022 · 英语 · 关联：Hive  
播客文字稿，以通俗方式解释 Hive 主密钥恢复论文三点结论（自定义密钥流、可猜的 keystream 偏移、无需私钥恢复 95% 主密钥）。  
<https://www.grc.com/sn/sn-859.pdf>

**92. Are Ransomware Decryption Tools Reliable?**  
Cyberly · 2025-03-19 · 英语 · 关联：解密工具可靠性  
评论文章，总结影响解密工具成功率的关键因素与局限性。  
<https://www.cyberly.org/en/are-ransomware-decryption-tools-reliable/index.html>

**149. 针对 Rhysida 勒索软件的数据解密方法（arXiv:2402.06440）**  
Kim, Kang, Baek, Kim, Kim（国民大学） · 2024-02 · 英语 · 关联：Rhysida  
公开 Windows 版 Rhysida 的解密方法：加密器用时间戳（32 位秒）作 CSPRNG 种子，可枚举重建密钥；配合间歇加密、多线程特征实现文件恢复，仅覆盖 Windows 加密器。  
<https://arxiv.org/abs/2402.06440>

**150. Rhysida 勒索软件解密方法（Computers & Security 2025）**  
国民大学团队 / Computers & Security · 2025 · 英语 · 关联：Rhysida  
期刊版论文，进一步阐述 Rhysida 密钥生成缺陷与 Windows 解密器实现细节，是 arXiv:2402.06440 的正式发表版本。  
<https://www.sciencedirect.com/science/article/abs/pii/S016740482500029X>

**151. Time as a Key: Breaking Rhysida Ransomware with the Attacker's Own Ciphertext**  
sigreturn.com · 2026 · 英语 · 关联：Rhysida（ESXi）  
技术报告：利用密文尾部 0x40C 字节 trailer（RSA-4096-OAEP 包裹密钥、IV、类型字段、OAEP label "Rhysida-0.1"）回放校验，定位 srand(time(NULL)) 的那一秒，从而恢复 ESXi 变种密钥。  
<https://sigreturn.com/papers/time-as-a-key/time-as-a-key.pdf>

**168. 2026 State of Malware**  
ThreatDown（Malwarebytes） · 2026-01 · 英语 · 关联：Qilin 等  
年度恶意软件报告：Qilin 为 2025 年最活跃勒索家族，并统计各家族受害者数与 RansomHub 停运后的流向。  
<https://www.threatdown.com/wp-content/uploads/2026/01/2026-TD-State-of-Malware-1.pdf>

## 中文资料（16）

**93. SnowSoul 勒索软件解密技术分析**  
360 安全 · 2025-11-18 · 中文 · 关联：SnowSoul  
完整逆向：AES-CBC + RSA-2048 混合加密，但文件前 8 字节为 IV、尾部 344 字节为 Base64 的 RSA 加密 AES 密钥；利用设计缺陷开发解密器并实测成功。  
<https://www.360.cn/n/12798.html>

**94. Hakbit 勒索病毒突袭国内，奇安信首发解密工具（含解密思路）**  
奇安信 / 安全客 · 2019-11-11 · 中文 · 关联：Hakbit  
公布密码学解密思路：用户 ID 内含被硬编码 PBKDF2 密钥加密的 base64 随机值，结合勒索信与加密文件即可恢复 AES key/IV。  
<https://www.anquanke.com/post/id/192673>

**95. 奇安信独家发布 WannaRen 勒索病毒密码计算工具**  
奇安信 · 2020-04-09 · 中文 · 关联：WannaRen  
作者公开 RSA 私钥后，奇安信发布密码计算工具，对加密文件自动计算解密口令并填入官方解密器。  
<http://hk.qianxin.com/news/detail?news_id=1323>

**96. WormHole 勒索病毒家族分析报告（含解密还原）**  
奇安信 / 安全内参 · 2024-11-26 · 中文 · 关联：WormHole  
分析 AES-256-CBC 与内置 RSA 公钥封装 key/iv 写入勒索信（用户 ID）；奇安信解密还原工具已集成该家族。  
<https://www.secrss.com/articles/72747>

**97. 被勒索后的 72 小时“生死时速”**  
腾讯云鼎实验室 / FreeBuf · 2022-12-26 · 中文 · 关联：综合/数据恢复  
真实案例复盘：关机保留现场、发现“仅加密部分字节”和“复制后删原件”两大缺陷，用数据恢复工具找回六七成图纸。  
<https://www.freebuf.com/articles/others-articles/353511.html>

**98. Stop 勒索病毒变种加密机制分析 部分情况下可解密恢复**  
腾讯安全御见 / FreeBuf · 2019-04-15 · 中文 · 关联：STOP/Djvu  
分析 .raldug 变种 Salsa20 加密与仅加密 150KB 的特性；总结三种可解密情形（在线失效接口、离线 key、不可解）并给出 STOPDecrypter。  
<https://m.freebuf.com/articles/200907.html>

**99. 恶意文件分析系列：从 0 到 1 分析获取某勒索病毒解密密钥（第三篇）**  
FreeBuf · 2023-05-10 · 中文 · 关联：样本逆向/密钥存储分析  
演示逆向 key.data 结构：由 not_random_num 与 tickcount 异或反推随机数、tickcount 与密钥，再输入 Antidote 解密，是自研解密器的完整范例。  
<https://m.freebuf.com/articles/endpoint/366134.html>

**100. 大范围传播的 .LIVE 勒索病毒分析（附勒索解密代码）**  
FreeBuf · 2024-02-08 · 中文 · 关联：.LIVE  
样本加密算法简单（固定 key/iv 数组），文末给出 Python 解密 demo：剥离尾部勒索信 ID、读取文件名长度并逆向解密重命名。  
<https://m.freebuf.com/articles/paper/391830.html>

**101. Conti 源码分析，天融信勒索解密工具已就位**  
天融信 / FreeBuf · 2022-04-29 · 中文 · 关联：Conti  
结合泄露源码分析 ChaCha20 + RSA 密钥结构；天融信利用获取的密钥提供 Conti 解密工具并给出使用方式。  
<https://m.freebuf.com/company-information/331666.html>

**102. 对 lucker 勒索病毒简单分析**  
网盾安全 · 2019-10-25 · 中文 · 关联：Lucker  
详细逆向与解密思路：每次读 16 字节 AES 加密，以最早加密文件时间戳为种子暴力枚举 PRNG，结合 PDF 文件头验证恢复密钥。  
<https://www.201301.com/article/2435.html>

**103. GandCrab 勒索软件为叙利亚受害者免费解密文件**  
安全内参 · 2018-10-22 · 中文 · 关联：GandCrab 1.0-5.0  
报道 GandCrab 作者为叙利亚受害者公开含 987 个密钥的 SY_keys.txt，并说明其仅对特定地区开放的策略。  
<https://www.secrss.com/articles/5850>

**104. 勒索软件 Shade 背后组织收手，放出 75 万个解密密钥**  
启明星辰 · 2020-04-29 · 中文 · 关联：Shade / Troldesh  
中文摘要：Shade 停止运营并在 GitHub 发布 75 万+ 密钥，密钥经验证可解全部 Shade 加密文件。  
<https://www.venustech.com.cn/new_type/aqjx/20200429/17597.html>

**105. 老牌勒索软件 Shade 公开所有解密密钥**  
安全内参 · 2020-04-28 · 中文 · 关联：Shade / Troldesh  
中文报道并引用 Shade 团队 GitHub 声明（github.com/shade-team/keys）及 Kaspersky 验证情况。  
<https://www.secrss.com/articles/19054>

**106. CyberArk 发布免费解密器白凤凰的在线版本**  
安全客 · 2024-02-01 · 中文 · 关联：White Phoenix/间歇加密  
中文介绍 White Phoenix 在线版（ZIP/PDF/Office，10MB 限制）及适用家族（BlackCat、Play、Qilin、BianLian、DarkBit）。  
<https://www.anquanke.com/post/id/293025>

**107. GandCrab 勒索软件兴衰史（头条文章）**  
微博头条文章 · 2019-06-11 · 中文 · 关联：GandCrab  
长文复盘 GandCrab 各版本与 Bitdefender/警方多次获取密钥、发布解密工具的经过。  
<https://card.weibo.com/article/m/show/id/2309404381962495224891>

**174. “Sorry”勒索病毒预警：可在信创系统主动传播，无密钥暂无可靠恢复**  
中国网（转国家计算机病毒应急处理中心） · 2026-08-11 · 中文 · 关联：Sorry（Linux）  
国家计算机病毒应急处理中心发布预警：该 Linux 勒索软件可在国内主流发行版（含信创系统）运行并主动传播，无密钥暂无可靠恢复方法，建议做好隔离与备份。  
<http://news.china.com.cn/2026-08/11/content_118641894.shtml>

## 开源实现与代码资料（42）

**108. CyberArk White Phoenix（间歇加密通用恢复）**  
CyberArk · 2023 起 · 英语 · 关联：间歇加密家族  
开源（Python）：通过拼接未加密块、逆转 hex/CMAP 编码恢复 PDF、Word/Excel/PPT、ZIP 等，在线版另有 10MB 限制。  
<https://github.com/cyberark/White-Phoenix>

**109. SRLabs Black Basta Buster**  
Security Research Labs (SRLabs) · 2024 · 英语 · 关联：Black Basta  
Python 脚本集（decryptauto.py 等），利用 64 字节 XChaCha20 keystream 复用恢复 2022-11 至 2023-12 的加密文件。  
<https://github.com/srlabs/black-basta-buster>

**110. Akira Bruteforce（Linux 版 GPU 密钥爆破）**  
Yohanes Nugroho · 2025-03 · 英语 · 关联：Akira（Linux）  
针对以纳秒时间戳为种子的 Yarrow PRNG 做 GPU 暴力枚举（1500 轮 SHA-256 派生），附完整说明与优化建议。  
<https://github.com/yohanes/akira-bruteforce>

**111. Truesec TSDecryptors（Chaos 家族解密器，GPLv3）**  
Truesec · 2022 · 英语 · 关联：Chaos / Onyx / Solidbit  
Chaos 家族多款解密器的开源实现（GPLv3），并作为 No More Ransom 官方工具来源。  
<https://github.com/Truesec/TSDecryptors>

**112. CERT-Polska：Phobos CUDA 解密器 POC**  
CERT Polska · 2024 · 英语 · 关联：Phobos  
Phobos 密钥派生弱点（PBKDF2 + 时间信息）GPU 暴力破解的概念验证实现。  
<https://github.com/CERT-Polska/phobos-cuda-decryptor-poc>

**113. Hive v5 keystream 解密器（密钥流恢复）**  
reecdeep · 2024 之前 · 英语 · 关联：Hive v5  
针对改版 Hive（v5/leeched keystream）的密钥流恢复脚本。  
<https://github.com/reecdeep/HiveV5_keystream_decryptor>

**114. Hive v5 文件解密器**  
reecdeep · 2024 之前 · 英语 · 关联：Hive v5  
配合 keystream 恢复结果对文件批量解密。  
<https://github.com/reecdeep/hivev5_file_decryptor>

**115. NoMoreRansom All-in-One（解密器镜像合集）**  
jamestiotio · — · 英语 · 关联：综合  
社区维护的 No More Ransom 解密器归档/自动下载脚本，便于离线获取与检索。  
<https://github.com/jamestiotio/NoMoreRansom>

**116. decryptors_archive（解密器逆向与样本归档）**  
hasherezade · — · 英语 · 关联：综合  
知名恶意软件分析者 hasherezade 的解密器/破解脚本与样本分析归档，适合学习解密算法实现。  
<https://github.com/hasherezade/decryptors_archive>

**117. Decrypt-ransomware（中文勒索解密工具集）**  
knownsec 知道创宇 · — · 中文 · 关联：综合（中文家族为主）  
中文社区整理的多款勒索病毒解密工具与源码集合。  
<https://github.com/knownsec/Decrypt-ransomware>

**118. WannaRen_decryptor（WannaRen 密码计算工具）**  
奇安信 RedDrip7 · 2020 · 中文/英语 · 关联：WannaRen  
配合泄露的 RSA 私钥计算每文件解密口令，交给官方解密器使用。  
<https://github.com/RedDrip7/WannaRen_decryptor>

**119. Hakbit_decryptor（Hakbit 解密器）**  
奇安信 RedDrip7 · 2019 · 中文/英语 · 关联：Hakbit  
利用用户 ID 与硬编码 PBKDF2 参数恢复 AES key/IV 的开源解密器。  
<https://github.com/RedDrip7/Hakbit_decryptor>

**120. Gentlemen 解密器**  
Bedrock-Safeguard · 2024 · 英语 · 关联：Gentlemen  
针对 Gentlemen 勒索家族的恢复工具与算法说明。  
<https://github.com/Bedrock-Safeguard/gentlemen-decryptor>

**121. Gunra Linux 解密器**  
78ResearchLab · 2024 · 英语 · 关联：Gunra（Linux）  
Gunra Linux 变种的解密实现（基于密钥生成弱点）。  
<https://github.com/78ResearchLab-Dev/gunra_linux_decrypt>

**122. AvaddonDecryptor**  
JavierYuste · 2021 · 英语 · 关联：Avaddon  
Avaddon 团伙退出并公布 293 万密钥后的社区解密实现。  
<https://github.com/JavierYuste/AvaddonDecryptor>

**123. LockBit 3.0 Linux 解密器**  
califio · 2024 · 英语 · 关联：LockBit 3.0（Linux/ESXi）  
LockBit 3.0 Black Linux 变种解密研究代码（配合日本警察等官方工具使用）。  
<https://github.com/califio/lockbit-v3-linux-decryptor>

**124. lockbit-rescue（第三方 LockBit 3.0 数据恢复工具包）**  
Saddytech · 2026 · 英语 · 关联：LockBit 3.0  
社区发布的 LockBit 3.0 恢复工具箱（未经厂商验证，使用前务必隔离测试）。  
<https://github.com/Saddytech/lockbit-rescue>

**125. Checkmarx JobDeCrypter**  
Checkmarx · — · 英语 · 关联：JobCrypter  
针对 JobCrypter 家族的 Java 解密工具（利用密钥生成规律）。  
<https://github.com/Checkmarx/JobDeCrypter>

**126. LooCipher Decryption Tool**  
CERT-Yoroi Malware ZLab · 2019 · 英语 · 关联：LooCipher  
利用 LooCipher 固定/弱密钥派生缺陷的解密工具。  
<https://github.com/CERT-Yoroi-Malware-ZLab/LooCipher_Decryption_Tool>

**127. HoSDecryptor**  
wh1te4ever · — · 英语 · 关联：HoS  
HoS 勒索家族解密实现。  
<https://github.com/wh1te4ever/HoSDecryptor>

**128. HomuWitch decryptor**  
infokek · — · 英语 · 关联：HomuWitch  
HomuWitch 家族基于自身 RNG 缺陷的解密器实现。  
<https://github.com/infokek/homuwitch-decryptor>

**129. ECH0RAIX decryptor**  
vricosti · 2021 · 英语 · 关联：ECH0RAIX（QNAP NAS）  
针对 QNAP 设备 ECH0RAIX 的 Linux/Python 解密脚本（利用弱密钥生成）。  
<https://github.com/vricosti/ech0raix_decryptor>

**130. Embrace decryptor**  
themaxx / TheMaks · 2023 · 英语 · 关联：Embrace  
Embrace 家族解密器源码（密钥流/种子弱点）。  
<https://github.com/themaks/embrace_decryptor>

**131. Gomasom Decryptor**  
Voraka · 2016 · 英语 · 关联：Gomasom  
Gomasom 家族解密实现。  
<https://github.com/Voraka/Gomasom_Decryptor>

**132. ransomware-xtbl-decrypt-tool**  
Sogeti ESEC Lab · 2016 · 英语 · 关联：XTBL  
XTBL 勒索软件解密工具源码。  
<https://github.com/sogeti-esec-lab/ransomware-xtbl-decrypt-tool>

**133. linux-ransomware-decrypter**  
eugenekolo · 2016 · 英语 · 关联：Linux.Encoder.1  
针对 Linux.Encoder.1 的早期解密脚本（利用 AES 密钥派生/存储缺陷）。  
<https://github.com/eugenekolo/linux-ransomware-decrypter>

**134. ESET CryDecryptor**  
ESET · 2017 · 英语 · 关联：Crysis/Dharma 前身等  
ESET 开源解密源码之一（与 ESET 免费解密工具配套）。  
<https://github.com/eset/cry-decryptor>

**135. WanaKiwi（WannaCry 内存密钥恢复）**  
Benjamin Delpy（gentilkiwi） · 2017 · 英语 · 关联：WannaCry  
从内存恢复素数重建 RSA 私钥并解密的经典开源实现（需未重启、XP-7）。  
<https://github.com/gentilkiwi/wanakiwi>

**136. Wannakey（WannaCry 内存素数扫描）**  
Adrien Guinet · 2017 · 英语 · 关联：WannaCry  
WanaKiwi 的前身，扫描加密进程内存中的素数。  
<https://github.com/aguinet/wannakey>

**137. CISA ESXiArgs-Recover**  
CISA · 2023 · 英语 · 关联：ESXiArgs  
官方 ESXi 配置恢复脚本：解析仅部分加密的 vmx 配置文件并自动重建。  
<https://github.com/cisagov/ESXiArgs-Recover>

**138. Cisco Talos pylocky 解密器**  
Cisco Talos · 2016 · 英语 · 关联：Locky  
Locky 解密器实现（Python/C），经典 RSA/AES 混合结构逆向参考。  
<https://github.com/Cisco-Talos/pylocky_decryptor>

**139. Cisco Talos TeslaDecrypt**  
Cisco Talos · 2016 · 英语 · 关联：TeslaCrypt  
TeslaCrypt 密钥恢复/解密参考实现。  
<https://github.com/Cisco-Talos/TeslaDecrypt>

**140. ThanatosDecryptor**  
rellerp · 2017 · 英语 · 关联：Thanos/Thanatos  
利用 Thanos 家族加密实现缺陷的 C# 解密器。  
<https://github.com/rellerp/ThanatosDecryptor>

**141. Ransomware-Decryptor-List（社区解密器清单）**  
alternat0r · 2026 · 英语 · 关联：综合  
社区维护的勒索解密工具/项目清单（2026 年更新），可作索引用于补充检索。  
<https://github.com/alternat0r/Ransomware-Decryptor-List>

**142. ransomware_decryptors（解密工具集合仓库）**  
certego · 2026 · 英语 · 关联：综合  
安全公司 Certego 整理的勒索解密器/方法集合仓库（2026）。  
<https://github.com/certego/ransomware_decryptors>

**143. ransomware-decryptors（解密器合集）**  
mstfknn · — · 英语 · 关联：综合  
GitHub 上的开源勒索解密器合集，覆盖多个公开家族。  
<https://github.com/mstfknn/ransomware-decryptors>

**144. Shade/Troldesh 公开密钥库**  
Shade Team（原作者） · 2020-04 · 英语 · 关联：Shade / Troldesh  
原作者公开的 75 万+ 解密密钥仓库（含 5 个主密钥与使用说明）。  
<https://github.com/shade-team/keys>

**156. INSITO：Rhysida ESXi 勒索恢复工具**  
IONSEC（Nir Halfon） · 2026-11-07 · 英语 · 关联：Rhysida（ESXi）  
单文件静态二进制（约 1.4 MB，x86-64，MIT），可直接在 ESXi BusyBox 中运行；针对 ESXi 加密器的 srand(time(NULL)) + glibc rand() 时间种子，利用密文尾部 trailer 回放枚举“那一秒”，实测多次 4/4 字节级恢复。  
<https://github.com/ionsec/insito>

**158. Memento：Linux 勒索软件运行时随机数记录与恢复工具**  
KDDI 総合研究所 · 2026-10-16 · 日语/英语 · 关联：Qilin / Babuk / DragonForce / Prince  
GPL-2.0-only 开源工具（Ubuntu 24.04 / x86-64）：记录阶段监控 CPU 指令型（prefetch/rdtsc 类）、系统调用型（getrandom 等）、vDSO 型三类 PRNG 取数并写入日志；恢复阶段按日志重生成候选密钥、以文件类型与熵自动判定恢复。  
<https://github.com/KDDIR-SEC/memento>

**161. f6-dfir/Ransomware — HScript 解密工具**  
F6（f6-dfir） · 2026-12 · 英语 · 关联：HScript  
F6 的勒索解密工具仓库，HScript 子目录提供 HScriptDec.7z；HScript 于 2026-11 出现，主要针对中东地区，加密文件后缀 .enc，勒索信 hacker_contact.txt，Telegram 联系方式 @fridayx33。  
<https://github.com/f6-dfir/Ransomware/tree/main/HScript>

**162. JASS-Decryptor（社区解密器）**  
Xyntrax（Rivitna 原始 Python 脚本） · 2026-10 · 英语 · 关联：JASS（.jass）  
针对 2026-10 出现的 .jass 样本（勒索信 LOCKED.txt）的 C# 图形化解密器：逆转每个文件前 20,000 字节的 XOR 变换并生成报告；样本疑为自制勒索，家族归属尚未最终确定，属社区工具、未经厂商验证。  
<https://github.com/Xyntrax/JASS-Decryptor>

**163. unmicro（Dev7 / Micro 解密器）**  
Rho-9 Systems · 2026-10 · 英语 · 关联：Dev7 / Micro  
免费社区工具，可恢复 Dev7/Micro 家族的 .cryptedmicro、.crpyted（原文拼写）、.dev7gang 以及 LarpStealer 衍生品 .yuli 文件；5.x 起以 formats.json 保存密钥设置，支持未见过的构建。  
<https://github.com/Rho-9-Official/Dev7-decryptor>
