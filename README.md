<div align="center">

**简体中文** ｜ [English](README.en.md)

<img src="docs/assets/banner.png" alt="OpenUnlocker — 开源勒索软件解密与文件恢复工具箱" width="100%" />

# OpenUnlocker

**开源、本地运行、只读扫描的 Windows 勒索文件解密工具箱**

把「勒索软件识别 → 家族画像 → 免费解密器指引 → 内置引擎解密 / 密钥恢复 → 应急流程」放进同一个桌面工具——所有分析都在本机完成，不联网、不遥测、绝不覆盖加密原件。

[![Release](https://img.shields.io/github/v/release/AevirtCN/OpenUnlocker?label=release&color=2563eb)](https://github.com/AevirtCN/OpenUnlocker/releases/latest)
[![License](https://img.shields.io/badge/license-AGPL--3.0-blue)](LICENSE)
[![Build](https://github.com/AevirtCN/OpenUnlocker/actions/workflows/build.yml/badge.svg)](https://github.com/AevirtCN/OpenUnlocker/actions/workflows/build.yml)
[![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11%20x64-0078D6)](https://github.com/AevirtCN/OpenUnlocker/releases/latest)
[![Tests](https://img.shields.io/badge/tests-108%20passed-brightgreen)](tests/OpenUnlocker.Core.Tests)
[![Stars](https://img.shields.io/github/stars/AevirtCN/OpenUnlocker?style=social)](https://github.com/AevirtCN/OpenUnlocker/stargazers)
[![Gitee](https://img.shields.io/badge/Gitee-aevirtcn%2FOpenUnlocker-c71d23)](https://gitee.com/aevirtcn/OpenUnlocker)

[下载 v1.0.5](#下载成品免安装) ｜ [功能总览](#它能做什么) ｜ [内置引擎](#内置引擎一览) ｜ [命令行 CLI](#命令行工具ouexe) ｜ [解密方法手册](docs/DECRYPTION-METHODS.md) ｜ [应急指南](#5-应急恢复指南guidepage)

| 225 个勒索家族 | 204 个扩展名特征 | 10 个内置引擎 | 17 类加密方法 | 108 项自动化测试 |
| :---: | :---: | :---: | :---: | :---: |
| 免费 143 · 部分 55 · 需密钥 26 · 无解 1 | 47 条文件头魔数 | 7 文件型 + 3 密钥恢复 | 10 类方案 + 7 类攻击面 | 覆盖真实加密向量 |

> **如果 OpenUnlocker 对你有帮助，欢迎点一个 Star，或转发给正需要它的人。** 遇到识别不了的样本、想补充家族或引擎，欢迎提 Issue / PR。

</div>

> **开源协议**：AGPL-3.0 ｜ **平台**：Windows 10 1809+ / Windows 11（x64、x86、ARM64）｜ **技术栈**：WinUI 3（Windows App SDK 1.6，.NET 8）+ 纯托管核心库 `OpenUnlocker.Core` + 命令行 `OpenUnlocker.Cli` ｜ **仓库**：GitHub <https://github.com/AevirtCN/OpenUnlocker> ｜ Gitee <https://gitee.com/aevirtcn/OpenUnlocker>

---

## 下载成品（免安装）

不想自己编译？直接下载编译好的发布包，**解压后双击 `OpenUnlocker.exe` 即可运行**——已内置 Windows App SDK，无需另装运行时。

| 下载渠道 | 链接 |
| --- | --- |
| **GitHub Releases（推荐）** | [`OpenUnlocker-v1.0.5-win-x64.zip`](https://github.com/AevirtCN/OpenUnlocker/releases/download/v1.0.5/OpenUnlocker-v1.0.5-win-x64.zip)（图形界面）<br>[`OpenUnlocker-v1.0.5-cli-win-x64.zip`](https://github.com/AevirtCN/OpenUnlocker/releases/download/v1.0.5/OpenUnlocker-v1.0.5-cli-win-x64.zip)（命令行 `ou.exe`） |
| **Gitee 发行版（国内）** | <https://gitee.com/aevirtcn/OpenUnlocker/releases/tag/v1.0.5> |

> - 系统要求：Windows 10 1809（17763）及以上 / Windows 11，x64。
> - 首次运行 SmartScreen 可能提示“未知发布者”——本程序未购买代码签名证书，点「更多信息 → 仍要运行」即可；所有源码公开在仓库内，也可以按下文自行编译。
> - 请把程序解压到**未被加密的分区**运行，先用少量样本验证，确认输出无误再批量处理。

---

## 它能做什么

| 页面 | 作用 |
| --- | --- |
| **扫描与识别** | 选择磁盘或目录后只读遍历，按内置特征库（勒索扩展名 + 勒索信文件名 / 内容标记）识别家族，给出加密文件数、算法、可解状态、推荐工具与处置建议。 |
| **解密与密钥恢复** | 7 个文件型解密引擎 + 3 个密钥恢复引擎，按所选引擎动态生成参数表单（v1.0.3 起新增 1–3 字节 XOR/ADD/SUB 暴破、ChaCha20/XChaCha20/Salsa20 流密码、TEA/XTEA/XXTEA 引擎）；结果写入独立输出目录并自动还原扩展名，批量解密默认多核并行。 |
| **勒索软件库** | 浏览、搜索、按可解状态筛选全部收录家族，查看别名、扩展名、勒索信特征、加密算法、解密状态、推荐工具与参考链接。 |
| **加密方法与引擎** | 17 类方法（10 类勒索加密方案 + 7 类按攻击面归纳的获取/恢复方法）的密钥体系、已知解密思路、代表家族与对应引擎；同时列出 10 个内置引擎的全部参数说明。 |
| **命令行 `ou.exe`** | 与图形界面同一核心库：`scan`（可导出 Markdown / JSON 报告）、`decrypt`、`recover`、`engines`、`families`、`methods`、`guide`、`version`，适合脚本化与批量处置。 |
| **应急恢复指南** | 从断网隔离、保留现场到尝试免费方案的 8 步标准处置流程，以及常用外部资源。 |
| **关于** | 版本、协议、仓库地址、功能速览、资料来源与免责声明。 |

### 关于「越全越好」的诚实说明

勒索加密方法没有「全集」可以穷尽——每年都有新的家族和变种。更重要的是：**现代勒索软件（AES + RSA / ChaCha20 + Curve25519）在密码学上没有捷径**，没有密钥就不可能通过任何工具直接解密。因此 OpenUnlocker 的设计是：

1. **内置可执行引擎**——覆盖所有存在已知弱点或已获得密钥材料的场景（1–3 字节 XOR/ADD/SUB 短密钥暴力破解、已知明文密钥流恢复、已知密钥的 XOR/AES/RC4/ChaCha20/Salsa20/TEA/XTEA/XXTEA 解密、AES 家族参数预设与 KDF、内存转储密钥搜索、RSA 私钥自动尝试填充解包会话密钥、PEM 私钥提取）。
2. **可扩展特征库**——把能公开查到的家族、扩展名、勒索信标记、算法、可解状态与免费工具链接集中到一个 JSON 里（当前 **225 个家族 / 204 个扩展名特征 / 17 类方法**），并诚实标注 `可免费解密 / 部分可解 / 需要专属密钥 / 暂无方案`，而不是把“解不了”的家族也写成支持。
3. **外部免费工具指引**——对需要厂商专用解密器的家族（STOP/Djvu、TeslaCrypt、GandCrab、WannaCry、LockBit 等），直接给出 No More Ransom、Emsisoft、Avast、Kaspersky No Ransom、KISA、CISA、ID Ransomware 等官方入口，以及 [docs/RESOURCES.md](docs/RESOURCES.md) 中整理的 174 项公开资料索引（官方目录、厂商分析、执法公告、学术论文、中文资料、42 个开源实现）。
4. **开放扩展**——新增家族只需编辑 `ransomware-db.json`；新增解密算法只需实现 `IFileDecryptEngine` 接口并注册到 `EngineCatalog`（见 [CONTRIBUTING.md](CONTRIBUTING.md)）。

---

## 截图与界面

> 主窗口为 WinUI 3 `NavigationView` 布局：左侧六个导航项（扫描 / 解密 / 库 / 方法 / 指南 / 关于），页面随窗口自适应，支持浅色 / 深色主题。以下均为程序真实运行时截图。

<p align="center">
  <img src="docs/assets/screenshot-scan.png" alt="扫描与识别：只读遍历并识别家族" width="49%" />
  <img src="docs/assets/screenshot-decrypt.png" alt="解密与密钥恢复：真实还原文件" width="49%" />
</p>
<p align="center"><sub>左：扫描与识别（ScanPage） · 右：解密与密钥恢复（DecryptPage）</sub></p>

<p align="center">
  <img src="docs/assets/screenshot-database-dark.png" alt="深色主题 · 勒索软件库" width="100%" />
</p>
<p align="center"><sub>深色主题 · 勒索软件库（DatabasePage）</sub></p>

---

## 快速开始

### 环境要求

- Windows 10 版本 1809（17763）或更高，或 Windows 11；x64 / x86 / ARM64
- 构建需要以下任一：
  - **Visual Studio 2022（17.8 或更高）** 并安装「使用 C++ 的桌面开发」与「WinUI 应用程序开发」相关组件（或“.NET 桌面开发”+ Windows App SDK）
  - 或 **.NET 8 SDK**（命令行构建，NuGet 需可访问以还原 `Microsoft.WindowsAppSDK`、`Microsoft.Windows.SDK.BuildTools`）

> 本仓库的 `OpenUnlocker.Core` 与单元测试是跨平台的，在 Linux / macOS 上也能 `dotnet test`；只有 `OpenUnlocker.App`（WinUI 3）需要 Windows 编译。

### 用 Visual Studio 2022

1. 打开仓库根目录的 `OpenUnlocker.sln`（内含 Core、App、Cli、Tests 四个项目）。
2. 平台选择 **x64**，配置选择 **Release**。
3. 按 F5 运行，或「生成 → 发布」得到可执行文件。

### 用命令行

```powershell
# 1. 运行核心库测试（跨平台）
dotnet test tests\OpenUnlocker.Core.Tests\OpenUnlocker.Core.Tests.csproj -c Release

# 2. 命令行工具 CLI（跨平台，发布为 Windows x64 单文件 ou.exe）
dotnet publish src\OpenUnlocker.Cli\OpenUnlocker.Cli.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o cli-out

# 3. 构建 WinUI 3 桌面应用（非打包 / 自包含 Windows App SDK）
#    方式 A（推荐）：使用 Visual Studio 的 MSBuild（已安装 VS 2022 后，在「开发者 PowerShell」中可直接调用 msbuild）
msbuild src\OpenUnlocker.App\OpenUnlocker.App.csproj /restore /p:Configuration=Release /p:Platform=x64 /p:WindowsAppSDKSelfContained=true /m

#    方式 B：先安装 .NET 8 SDK；若机器上已安装 VS 2022，也可尝试
dotnet build src\OpenUnlocker.App\OpenUnlocker.App.csproj -c Release -p:Platform=x64
```

> 说明：WinUI 3（Windows App SDK）的 XAML 编译依赖 Visual Studio 的 MSBuild 任务（`PriGen` / `AppxPackage`），**只装纯 .NET SDK 的机器上 `dotnet build` 可能报 `MSB4062 ... ExpandPriContent`**；这时请改用方式 A，或在 Visual Studio 2022 里直接构建。本仓库的 GitHub Actions 工作流使用 `msbuild` 在 `windows-latest` 上实测通过（生成 `OpenUnlocker.dll` 并打包上传 `OpenUnlocker-win-x64` 制品，同时构建冒烟测试并上传命令行 `OpenUnlocker-cli-win-x64` 制品）。

构建产物位于 `src\OpenUnlocker.App\bin\x64\Release\net8.0-windows10.0.19041.0\win-x64\OpenUnlocker.exe`（不同 SDK 版本路径可能略有差异）。项目设置为 `WindowsPackageType=None` + `WindowsAppSDKSelfContained=true`，无需安装 Windows App Runtime 即可直接运行。

也可以直接使用 GitHub Actions 的 `Build` 工作流（`.github/workflows/build.yml`）在 `windows-latest` 上自动测试并构建。

---

## 命令行工具（`ou.exe`）

v1.0.3 起随发行版提供独立的命令行工具（单文件、自包含，无需安装 .NET 运行时），与图形界面共用 `OpenUnlocker.Core`：

```text
ou scan <路径> [--out 报告.md|.json] [--json] [--no-recursive]
ou decrypt <引擎ID> [--key 值] [--key-format hex|base64|utf8] [--plaintext 文本|@文件] [--cipher 文本|@文件] [--set 选项=值]... [--out 目录] [--jobs N] [--json] <文件或目录...>
ou recover <引擎ID> <材料文件> [--private-key 文本|@文件] [--sample 文件] [--plaintext 文本|@文件] [--set 选项=值]...
ou engines [--json] | families [--status free|partial|key|none] [--search 词] [--json]
ou methods [--json] | guide [家族ID] | version | help
```

| 命令 | 说明 |
| --- | --- |
| `scan` | 只读扫描目录或单个文件，输出识别到的家族、加密文件数与处置建议；`--out report.md` 或 `--out report.json` 可同时导出 **Markdown / JSON 报告**（报告包含按家族汇总表、加密文件清单、方法建议，便于留档或提交工单）。 |
| `decrypt` | 用指定引擎批量解密；默认输出到 `./OpenUnlocker_Restored`，绝不覆盖原件；默认并行度为 CPU 核数（`--jobs 1` 可改为串行）。例如：`ou decrypt shortkey-bruteforce --set maxKeyLength=3 --out D:\Restored D:\Encrypted`；`keystream-recovery` 用 `--plaintext @原件 --cipher @原件.后缀` 提供已知明文/密文对；未指定 `--key-format` 时沿用引擎自身的 `keyFormat` 选项（如 `--key secret --set keyFormat=utf8`）。 |
| `recover` | 运行 `key-search`（内存转储找 AES/RC4 密钥）、`rsa-unwrap`（私钥解包会话密钥）、`pem-extract`（提取 PEM 私钥）。`--private-key @private.pem` 可直接从文件读取。 |
| `engines` / `families` / `methods` / `guide` | 查看引擎与全部参数（`--json` 便于脚本读取）、检索特征库、查看方法库、查看通用或指定家族的恢复指南。 |
| `version` | 显示 CLI 与核心库版本。 |

退出码：`0` 成功；`1` 存在失败文件 / 未找到家族等运行错误（`decrypt` 仅在无失败且至少成功恢复 1 个文件时返回 `0`）；`2` 参数用法错误。

---

## 使用说明（逐项）

### 1. 扫描与识别（ScanPage）

1. 在顶部输入框填入要扫描的目录（默认是当前用户目录），或点「浏览…」选择文件夹。
2. 点「开始扫描」。扫描是**只读**的：只遍历文件名、扩展名和勒索信的前 64 KB 内容，不写入、不改名、不删除。
3. 扫描完成后：
   - **识别出的家族**：列出命中的每个家族及其加密文件数、总体积、置信度、状态（可免费解密 / 部分可解 / 需要专属密钥 / 暂无方案）、加密算法与建议；
   - **发现明细**：列出被识别的加密文件与勒索信（最多展示 3000 条），显示文件名、类型、家族、置信度与说明；
   - 顶部「扫描结果」信息条汇总：检查文件数、加密文件数、勒索信数、识别出的家族数与耗时。
4. 识别依据：
   - 扩展名匹配（如 `.locky`、`.djvu`、`.wannacry`），置信度 0.9；
   - 勒索信文件名匹配（如 `_readme.txt`、`HOW_TO_DECRYPT.txt`，支持 `*` `?` 通配符），置信度 0.9；
   - 通用文件名（`readme.txt`、`info.txt` 等）不单凭文件名命中，还要求内容包含特征标记（如 `decrypt`、`bitcoin` 组合），置信度 0.85。
5. 未发现任何特征但确信被加密时：到「勒索软件库」核对扩展名，或把样本提交到 <https://id-ransomware.malwarehunterteam.com/> 进一步识别。

### 2. 解密与密钥恢复（DecryptPage）

页面分为五段：① 文件解密引擎与参数 → ② 已知明文 / 对应密文 → ③ 密钥恢复 → ④ 待处理文件列表 → ⑤ 输出与结果。

**① 选择文件解密引擎**：每个引擎的参数由引擎自己声明，切换引擎时下方会自动重建对应的参数表单（下拉框或文本框）。各引擎的详细参数见 [docs/DECRYPTION-METHODS.md](docs/DECRYPTION-METHODS.md)。

**② 已知明文对（可选，用于“已知明文密钥流恢复”）**：
- 「已知明文样本（原始文件）」：未加密的原文件样本（备份、邮件附件、同目录未加密副本等；工具读取其前 4 KB）；
- 「对应密文样本（加密后文件）」：它被同一密钥加密后的文件；
- 在 ③ 中的「已知明文提示（可选，优先级更高）」文本框里也可以直接填写已知明文文本（例如 `%PDF-1.7` 或文件头几字节），填写后优先于文件。

**③ 密钥恢复**（从内存转储 / 私钥 / RSA 加密的密钥块里找密钥）：
1. 在「密钥恢复引擎」下拉里选引擎（`key-search` / `rsa-unwrap` / `pem-extract`），下方同样动态生成参数；
2. 选择「材料文件」：内存转储（`.dmp`/`.raw`/`hiberfil.sys`）、被 RSA 加密的会话密钥块，或任意待扫描文件；
3. 如所选引擎用到：在「加密文件样本（验证候选密钥）」选择任一被加密文件（读取前 512 字节作为样本），或在最下方的「PEM 私钥」多行框填写/粘贴 `-----BEGIN PRIVATE KEY----- …` 或十六进制 DER（`pem-extract` 提取成功后也会回填到这里）；
4. 点「恢复密钥」：
   - `key-search` / `rsa-unwrap` 成功后会把密钥以 Hex 填入下方「密钥材料」框，并自动把密钥格式切到 hex；若恢复出的是 16/24/32 字节对称密钥且当前是默认引擎或 `shortkey-bruteforce`，还会自动切到 `aes-key`（`pem-extract` 之外的恢复引擎 `rsa-unwrap` 默认 `padding=auto`，自动依次尝试 PKCS#1 v1.5 与 OAEP-SHA1/256/512）；
   - `pem-extract` 成功后会把提取到的 PEM 私钥填入「RSA 私钥（PEM）」框；
   - 过程日志显示在「恢复结果」区域。

**④ 添加要解密的文件**：
- 「添加文件…」：多选文件；
- 「扫描文件夹并收集加密文件…」：选择文件夹，只读扫描后把识别为加密文件的路径自动加入列表（不包含勒索信）；
- 「清空列表」：清空文件列表与结果。

**⑤ 输出与执行**：
- 「密钥材料」+「格式（hex / base64 / utf8 / …）」：选 `aes-key`、`rc4-key`、`xor-keyed` 时填写。Hex 允许空格与 `0x` 前缀；utf8 直接把文本当作字节（可配合 PBKDF2 / MD5 等派生方式作为口令）；raw 派生时若材料长度恰为 16 / 24 / 32 字节，会按实际长度（AES-128 / 192 / 256）直接使用。
- 「输出目录」：默认 `%USERPROFILE%\OpenUnlocker_Restored`；
- 「解密成功后删除加密文件」复选框默认**不勾选**；勾选后，凡引擎返回成功且已写出输出文件的条目都会删除对应加密原件（有显著风险，请先备份并用少量样本验证）；
- 点「开始解密」，每条结果表明 成功 / 失败 / 跳过 与置信度、输出路径，顶部汇总成功数、失败数、跳过数、恢复字节数与耗时；v1.0.3 起批量解密默认多核并行（并行度为 CPU 核数的一半，限定 1–8），每个文件的输出路径在开始前已按“不覆盖”规则确定，因此并行时也不会互相覆盖。
- **安全约定**：输出文件绝不覆盖原文件；自动剥离特征库中已知的勒索扩展名（最多 4 层，如 `合同.docx.locky` → `合同.docx`）；若目标已存在则在扩展名前插入 `.restored`、`.restored2`…（如 `合同.restored.docx`）；原始加密文件默认原样保留。

### 3. 勒索软件库（DatabasePage）

- 顶部搜索框对名称、别名、扩展名、算法、工具、备注做全文匹配（大小写不敏感）；
- 状态下拉可按「全部状态 / 可免费解密 / 部分可解 / 需要专属密钥 / 暂无方案」筛选；
- 左侧列表按「可免费解密 > 部分可解 > 需要专属密钥 > 暂无方案」再按名称排序；
- 右侧详情面板展示：名称、状态徽章、加密算法、首次出现时间、扩展名清单、勒索信文件名特征、推荐工具、参考链接、备注。

### 4. 加密方法与引擎（MethodsPage）

- 上半部分：17 类方法的名称、加密方案（密钥体系）、解密思路（攻击面）、代表家族、对应引擎与备注——前 10 类是加密方案分类（AES+RSA、Salsa20+RSA、ChaCha20+Curve25519、nonce 重用、RC4、XOR 短密钥、口令 KDF、AES-ECB、MBR 级加密等），后 7 类按“解密所依赖的弱点”归纳（密钥直接获取、PRNG 时间种子、间歇加密重建、运行时密钥托管、内存取证、无密钥数据恢复、运行时随机数记录）；
- 下半部分：7 个文件解密引擎与 3 个密钥恢复引擎，列出每个引擎的分类、是否需要密钥、功能说明与全部参数默认值。

### 5. 应急恢复指南（GuidePage）

按顺序列出 8 步处置流程：

1. 立刻断开网络并隔离受感染设备；
2. 保留现场：不要删除加密文件与勒索信；
3. 用 OpenUnlocker 扫描并识别家族；
4. 优先尝试免费方案；
5. 检查备份与卷影副本；
6. 内存取证（Windows 7 时代或较弱实现有效）；
7. 保留样本，等待后续解密器；
8. 解密时坚持“只写副本、不覆盖原件”。

页面顶部有“不建议支付赎金”的警告条，底部提供 No More Ransom、Emsisoft、Avast、Kaspersky No Ransom、ID Ransomware、WanaKiwi 等外部资源链接。

### 6. 关于（AboutPage）

版本、AGPL-3.0 许可说明、GitHub / Gitee 仓库地址、功能速览、特征库来源致谢与免责声明。

---

## 内置引擎一览

### 文件型引擎（`IFileDecryptEngine`，7 个）

| 引擎 ID | 名称 | 需要密钥 | 覆盖场景 |
| --- | --- | --- | --- |
| `shortkey-bruteforce` | 短密钥暴力破解（XOR / ADD / SUB） | 否 | 无需密钥：1 / 2 / 3 字节固定密钥的 XOR、ADD（密文=明文+密钥）、SUB（密文=明文−密钥）循环加密；默认 `mode=auto`（三种变换取最优）、`maxKeyLength=2`。2 字节 65 536 种、3 字节约 1 677 万种候选，用 3 字节并行枚举 + 文件头魔数预筛 + 47 条格式签名评分，命中高置信签名立即停止。覆盖 Xorist、Nemucod 及大量自制 XOR/ADD/SUB 锁。v1.0.2 的旧 ID `xor-bruteforce` 仍可作为别名使用。 |
| `keystream-recovery` | 已知明文密钥流恢复 | 否 | 已知明文/密文对恢复 XOR/ADD/SUB 密钥流（`mode` 新增 `auto`，三种变换按输出评分取优）并可重复作用于同族文件（STOP/Djvu 的 Salsa20 同密钥流、NanoLocker 等）。 |
| `xor-keyed` | XOR / ADD / SUB 已知密钥 | 是 | 已知短密钥或口令，支持 XOR/ADD/SUB、Hex/UTF8/Base64 密钥格式及重复方式。 |
| `aes-key` | AES 密钥解密 | 是 | 拿到 AES 会话密钥或口令后的文件还原：CBC / ECB / CFB-128 / CTR，128/192/256 位，raw/MD5/SHA1/SHA256/SHA384/SHA512/PBKDF2(SHA1/SHA256/SHA512) 派生（PBKDF2 盐支持 Hex 或 Base64），IV 取全零/密文前缀/密文后缀/固定值，PKCS7/无填充/零填充；新增家族参数预设 `preset=hiddentear`（一键套用 HiddenTear 默认参数）。 |
| `rc4-key` | RC4 密钥解密 | 是 | 拿到 RC4 会话密钥或口令后的还原，支持多种派生方式（含 SHA-384、PBKDF2-SHA512）与 drop 字节数（0/256/768/3072，常见于 RC4 变种）。 |
| `stream-cipher-key` | ChaCha20 / XChaCha20 / Salsa20 流密码解密 | 是 | 新增。拿到 32 字节密钥后的流密码还原：`algorithm` 可选 chacha20（12 字节 nonce，也兼容 8 字节 nonce 的 64 位计数器原版）、xchacha20（24 字节 nonce，HChaCha20 派生子密钥）、salsa20（8 字节 nonce）；支持初始块计数器、任意密钥派生（raw 直接作 32 字节密钥）与 PBKDF2 盐/迭代。覆盖使用 ChaCha20/Salsa20 的勒索软件在密钥泄露、内存取证或密钥流复用后的还原本体（如 Black Basta 的 keystream 利用、STOP/Djvu 等 Salsa20 变种）。 |
| `xtea-key` | TEA / XTEA / XXTEA 密钥解密 | 是 | 新增。拿到 16 字节密钥后的分组密码还原：`algorithm` 可选 xtea / tea / xxtea；TEA/XTEA 支持 ECB / CBC、32 或 64 轮、小端或大端字序、IV、PKCS7 / 无填充 / 零填充；XXTEA 为整文件变长分组模式（自动按 4 字节字长度处理）；支持密钥派生与 PBKDF2 盐/迭代。覆盖使用 TEA 家族的勒索软件（部分 Petya 系/自制锁/老式变种）。 |

### 密钥恢复引擎（`IKeyRecoveryEngine`，3 个）

| 引擎 ID | 名称 | 作用 |
| --- | --- | --- |
| `key-search` | 内存转储密钥搜索 | 在内存转储/大文件中按步长滑动搜索 AES/RC4 密钥候选，用密文样本解密后的文件签名（强魔数、`ftyp`、高可信文本）打分避免误报；支持 raw、iv-prefix 与 v1.0.3 新增的 iv-suffix 三种密文布局。 |
| `rsa-unwrap` | RSA 私钥解包会话密钥 | 用 PEM 私钥（或 Hex / Base64 编码的 DER）解开被 RSA 加密的会话密钥块；`padding` 默认 `auto`，自动依次尝试 PKCS#1 v1.5 与 OAEP-SHA1/256/512，得到对称密钥后交给 `aes-key` / `rc4-key`。 |
| `pem-extract` | PEM 私钥提取 | 从内存转储或大文件中提取 `-----BEGIN ... PRIVATE KEY-----` 块，结果填入「RSA 私钥（PEM）」框。 |

> 每个参数的取值、默认值和调参建议见 [docs/DECRYPTION-METHODS.md](docs/DECRYPTION-METHODS.md)。

---

## 特征库统计

| 指标 | 数值 |
| --- | --- |
| 收录家族 | 225 |
| 去重扩展名特征 | 204 |
| 方法与方案分类 | 17（10 类加密方案 + 7 类攻击面方法） |
| 状态：可免费解密（`free`） | 143 |
| 状态：部分可解（`partial`） | 55 |
| 状态：需要专属密钥（`key`） | 26 |
| 状态：暂无方案（`none`） | 1 |
| 内置引擎 | 10（7 个文件型 + 3 个密钥恢复） |
| 特征库更新日期 | 2026-12-23 |
| 参考资料索引 | 174 项（[docs/RESOURCES.md](docs/RESOURCES.md)） |

特征库是一份内嵌 JSON（`src/OpenUnlocker.Core/Data/ransomware-db.json`），结构示例：

```json
{
  "id": "stop-djvu",
  "name": "STOP / Djvu",
  "aliases": ["STOP", "Djvu", "STOP/Djvu"],
  "firstSeen": "2018-01",
  "extensions": [".djvu", ".jpeg", ".djvus", "..."],
  "noteNames": ["_readme.txt"],
  "noteMarkers": ["...", "..."],
  "algorithm": "Salsa20 + RSA-1024/2048（离线密钥）",
  "status": "partial",
  "engine": "keystream-recovery",
  "tool": "Emsisoft STOP/Djvu Decryptor / Kaspersky 等（取决于变种）",
  "url": "https://www.emsisoft.com/en/ransomware-decryption-tools/stop-djvu",
  "notes": "..."
}
```

各状态含义：

- **可免费解密（`free`）**：已公开主密钥或算法弱点，可用对应工具或内置引擎直接还原（如 TeslaCrypt、Nemucod、部分 Xorist）；
- **部分可解（`partial`）**：仅部分变种/条件下的文件可恢复（如 STOP/Djvu 离线密钥仅 `.t1` 结尾 ID 可解，在线 ID 需已知明文密钥流恢复或等待）；
- **需要专属密钥（`key`）**：现代强加密，必须拥有对应私钥/会话密钥（如 LockBit、Conti、Revil 等 RaaS 家族），可通过厂商泄露密钥、内存转储或私钥解包恢复；
- **暂无方案（`none`）**：目前没有公开免费解密方案，仅能保存样本等待。

---

## 项目结构

```
OpenUnlocker/
├─ LICENSE                      AGPL-3.0 全文
├─ OpenUnlocker.sln             Visual Studio 解决方案（Core / App / Cli / Tests）
├─ README.md / README.en.md     简体中文 / English
├─ CONTRIBUTING.md / SECURITY.md / CHANGELOG.md
├─ docs/
│  ├─ DECRYPTION-METHODS.md     17 类方法与各引擎参数详解
│  ├─ ARCHITECTURE.md           架构说明
│  ├─ RESOURCES.md              174 项参考资料索引（由 CSV 生成，含链接与要点）
│  └─ references/               资料汇编原文（docx）与资料索引原始 CSV
├─ .github/workflows/build.yml  Windows CI：测试 Core + 构建 WinUI3 应用 + 发布命令行 ou.exe
├─ src/
│  ├─ OpenUnlocker.Core/        跨平台纯托管核心库（net8.0）
│  │  ├─ Data/ransomware-db.json      内嵌特征库
│  │  ├─ Models/                      RansomwareFamily / EncryptionMethod / ScanFinding / EngineRequest ...
│  │  ├─ Database/RansomwareDatabase  加载、扩展名/勒索信匹配
│  │  ├─ Detection/RansomwareIdentifier
│  │  ├─ Scanning/FileScanner         只读扫描
│  │  ├─ Engines/                     引擎契约、短密钥暴破、XOR/AES/RC4/ChaCha20/TEA 系列、密钥恢复、文件签名识别（47 条魔数）、密钥派生
│  │  ├─ Services/DecryptService      批量解密（可并行）、不覆盖原件、还原扩展名
│  │  ├─ Services/ReportExporter      扫描报告导出（Markdown / JSON）
│  │  └─ Services/RecoveryGuide       通用步骤与家族建议文本
│  ├─ OpenUnlocker.App/         WinUI 3 桌面应用（net8.0-windows10.0.19041.0）
│  │  ├─ App.xaml / MainWindow.xaml   NavigationView 六个页面
│  │  ├─ Pages/                 ScanPage / DecryptPage / DatabasePage / MethodsPage / GuidePage / AboutPage
│  │  ├─ ViewModels/            ObservableObject、Scan/Decrypt/Database ViewModel、条目 ViewModel
│  │  └─ Services/PickerService 文件/文件夹选择器（WinRT 初始化窗口句柄）
│  └─ OpenUnlocker.Cli/         命令行工具（net8.0，程序集名 ou，发布为单文件 ou.exe）
└─ tests/OpenUnlocker.Core.Tests/  xUnit 108 项测试（引擎、服务、报告导出、特征库）
```

---

## 测试

```powershell
dotnet test tests\OpenUnlocker.Core.Tests\OpenUnlocker.Core.Tests.csproj -c Release
```

当前 108 个测试全部通过，覆盖：

- 特征库完整性（225 家族、扩展名/勒索信匹配、通用文件名不误报、JSON 必填字段）、新增家族（DoNex、WannaRen、Lorenz、SnowSoul、Onyx、Solidbit、Hakbit、ESXiArgs、AtomSilo/LockFile、BTCWare、Paradise、8base，以及 v1.0.5 扩充的 No More Ransom 家族与 HScript / JASS / Dev7 / Citrus 等）与方法库 17 类校验；
- `aes-key`（CBC/ECB/CFB/CTR、128/256 位、多派生方式、IV 前缀/固定、PKCS7/无填充）；
- `rc4-key`（含经典 `Key`/`Plaintext` → `BBF316E8D940AF0AD3` 向量、drop 参数）；
- `shortkey-bruteforce`（原 `xor-bruteforce`）/ `xor-keyed` / `keystream-recovery`（XOR/ADD/SUB、已知明文恢复重复密钥流）；
- `key-search`（内存转储 AES/RC4 密钥搜索、raw 与 iv-prefix 布局、误报抑制）、`rsa-unwrap`（PKCS#1 v1.5 / OAEP）、`pem-extract`；
- `DecryptService`（输出目录不覆盖、重名追加 `.restored`、剥离勒索扩展名、失败/跳过统计；v1.0.3 新增多核并行、同名输入并行写出不互相覆盖、取消令牌）；
- `FileScanner`（只读扫描、隐藏文件、勒索信与加密文件识别）；
- `RecoveryGuide`；
- **v1.0.4 新增 16 项回归用例（`V104RegressionTests.cs`）**：短密钥暴破 `minScore` 非法值/失败模式提示、`xor-keyed` 非法 `mode`、AES/XTEA 非法枚举参数、12 字节 nonce 计数器 32 位上限、`key-search` 提示长于样本（AES/RC4）、非法 `algorithms`、全零开头 ISO 预筛、单文件扫描、通用文件名勒索信内容标记识别、并行解密进度回调串行化、特征库引擎 ID/扩展名一致性、报告反引号转义；
- **v1.0.3 新增 33 项用例**：`shortkey-bruteforce`（auto / 单字节 XOR / 3 字节 XOR / 3 字节 SUB、明文评分、旧 ID 别名）、`stream-cipher-key`（ChaCha20 / XChaCha20 / Salsa20 参考向量、计数器、密钥派生）、`xtea-key`（XTEA / TEA / CBC 大端 64 轮 / XXTEA、密钥派生）、AES 预设与 Base64 盐 / 新 KDF、RSA 自动填充与 Base64 DER、`key-search` 的 iv-suffix、47 条魔数签名与短密钥预筛、`ReportExporter`（Markdown / JSON 转义与截断）。

---

## 资料汇编与参考索引

仓库的 `docs/references/` 收录了两份配套资料，`docs/RESOURCES.md` 是可直接检索的 Markdown 版索引：

- **《勒索软件解密方法整理——面向开源勒索解密工具开发的资料汇编》**（`docs/references/ransomware-decryption-methods-2026-12.docx`）：按“解密所依赖的弱点类型”归纳为五类方法，并给出 17 个典型家族的加密结构、公开弱点、可用工具与边界，以及面向开源解密工具的开发建议（识别 → 密钥恢复 → 文件重建 → 执行与验证 → 报告与回滚）。
- **资料索引 174 项**（`docs/references/decryption-resources-174.csv` → `docs/RESOURCES.md`）：官方项目与工具目录 18、技术分析/解密原理与公告 60、执法行动与政府指南 18、学术论文与研究 20、中文资料 16、开源实现与代码资料 42。

据此，OpenUnlocker 的特征库补充并修订了以下内容：

| 攻击面方法（Methods 页后 7 类） | 代表家族 / 工具 | 与 OpenUnlocker 的关系 |
| --- | --- | --- |
| 密钥 / 主密钥直接获取 | GandCrab v4–5.2、Shade、REvil、Hive v1–v4、LockBit 3.0、Babuk/Tortilla | `rsa-unwrap`（PEM 私钥解包）+ `aes-key`/`rc4-key`；其余用官方解密器 |
| 伪随机数种子可预测 | Akira（Linux 时间戳种子、2026 Windows 版 uptime 种子）、Rhysida（Windows 秒级时间戳、ESXi srand/rand）、lucker、Phobos | 外部 GPU 枚举工具（akira-bruteforce、INSITO 等）；拿到密钥后用 `aes-key` |
| 间歇加密 / 部分加密重建 | BlackCat/ALPHV、Play、Qilin、BianLian、DoNex、Lorenz、ESXiArgs | 外部 White Phoenix、CISA ESXiArgs-Recover；结果标注为“部分恢复” |
| 运行时密钥托管与止损 | PayBreak、PRNG 钩子、CryptoDrop/CryptoLock | 事前防护方案，指南中作为建议 |
| 内存取证恢复密钥 | WannaCry（WanaKiwi）、通用会话密钥残留 | `pem-extract` → `rsa-unwrap`、`key-search` |
| 无密钥数据恢复 | 卷影副本 / 备份、ESXiArgs 配置重建 | 指南优先建议备份与快照恢复 |
| 运行时随机数记录 | KDDI Memento（Qilin、Babuk、DragonForce、Prince） | 事前部署的记录/恢复工具，OpenUnlocker 不内置钩子 |

本次新增或修订的家族包括：DoNex / DarkRace / Muse、ESXiArgs、Hakbit、WannaRen、Lorenz、Onyx、Solidbit、Yashma / AstraLocker、WormHole、SnowSoul、.LIVE、lucker，以及 Hive、Akira、Black Basta、Babuk（含 Tortilla）、BianLian、Rhysida、Chaos、GandCrab、REvil、Shade/Troldesh、WannaCry、Conti、STOP/Djvu 等条目的状态、工具、链接与适用边界说明。

v1.0.3 补充（依据 No More Ransom、Avast、Emsisoft 官方目录核对）：AtomSilo / LockFile（Avast 免费解密器，`.atomsilo` / `.lockfile`）、BTCWare（Avast 免费解密器，`.btcware` / `.cryptobyte` / `.cryptowin` / `.theva` / `.onyon`）、Paradise（Emsisoft 免费解密器，Salsa20 + RSA-1024，`.paradise` / `.2k19sys` / `.p3rf0rm4` / `.exploit` / `.immortal` / `.sambo` / `.FC` 等）、8base（Phobos 系载荷，`.8base`，No More Ransom 已列出 Phobos / 8base 解密器，部分可解），并更新 Phobos 条目的工具与链接。

v1.0.5 补充（并入 2026 年 12 月两轮公开调研）：按 No More Ransom 目录补齐 110 余个此前缺失的家族（家族数 97 → 225，扩展名 188 → 204），新增 HScript、JASS、Dev7 / Micro、Citrus、Weaxor、DeadLock、The Gentlemen、DragonForce、SafePay、Krybit、Sorry 等 2026 年家族；修正 Rhysida（2024-02 国民大学 + KISA Windows 解密器；2026-11 IONSEC INSITO 补 ESXi）、Phobos / 8base（日本警察厅 2025-07-18 PhDec 解密器）、LockBit、Qilin、Akira 的时间线与适用边界；新增第 17 类方法 `runtime-randomness-record`（KDDI Memento）。资料索引由 144 项扩至 174 项，同步更新 `docs/DECRYPTION-METHODS.md`、`docs/RESOURCES.md` 与《勒索软件解密方法整理》Word 汇编，详见 [CHANGELOG.md](CHANGELOG.md)。

---

## Star 与参与

如果这个项目曾帮你恢复过文件，或者在关键时刻给了你多一个选择，欢迎：

- 点一个 **Star**（GitHub / Gitee 页面均可），让更多正在被勒索的人能搜到它；
- 把项目分享给可能需要的人、安全社区或技术群；
- 提 Issue / PR：补充新的勒索家族特征（`src/OpenUnlocker.Core/Data/ransomware-db.json`）、新增解密引擎，或改进文档与翻译；
- 在 Issue 中反馈你遇到的、OpenUnlocker 尚未覆盖的样本（请勿上传真实受害者隐私数据）。

---

## 安全与法律声明

- 本工具**仅用于帮助受害者恢复自己拥有或已获明确授权的数据**，以及安全研究与教学；不得用于任何非法用途。
- 扫描为只读操作；解密输出始终写入独立目录且绝不覆盖原件。请在任何批量操作前自行备份，并先用 1–2 个样本文件验证密钥与参数。
- 内置引擎不包含任何“暴力破解强加密”的不实承诺：AES+RSA / ChaCha20+Curve25519 等现代方案只有拿到密钥才可能解密。
- 特征库中的状态、工具与链接基于公开资料整理，厂商支持列表随时可能变化，请以链接页面的实时说明为准。
- 本软件按 AGPL-3.0 协议「按原样」提供，不附带任何明示或默示担保。

## 许可

[GNU Affero General Public License v3.0 (AGPL-3.0)](LICENSE)

你可以自由使用、修改、分发本软件；若你分发修改版本，或通过网络向用户提供本软件的功能，必须按照 AGPL-3.0 公开完整的对应源码并保留相同许可。

## 致谢与资料来源

- [No More Ransom — Decryption Tools](https://www.nomoreransom.org/en/decryption-tools.html)
- [Emsisoft Ransomware Decryption Tools](https://www.emsisoft.com/en/ransomware-decryption-tools/)
- [Avast Ransomware Decryption Tools](https://www.avast.com/ransomware-decryption-tools)
- [Kaspersky No Ransom](https://noransom.kaspersky.com/)
- [ID Ransomware](https://id-ransomware.malwarehunterteam.com/)
- [WanaKiwi](https://github.com/gentilkiwi/wanakiwi)
- 各家族公开技术分析报告（Check Point、Cisco Talos、Brandefense 等）