# 架构说明

OpenUnlocker 由三个项目加一组测试组成，核心逻辑与界面严格分离，使绝大部分代码可以在没有 Windows 的机器上编译和测试。

```
┌────────────────────────────────────────────────────────────┐
│  OpenUnlocker.App  (WinUI 3 / net8.0-windows10.0.19041.0)  │
│  MainWindow (NavigationView)                               │
│   ├─ ScanPage       ← ScanViewModel      ─┐                │
│   ├─ DecryptPage    ← DecryptViewModel    │  调用          │
│   ├─ DatabasePage   ← DatabaseViewModel   ├──────────────► │  OpenUnlocker.Core (net8.0, 纯托管)
│   ├─ MethodsPage    （直接读 Core 数据）   │                │   ├─ RansomwareDatabase（内嵌 JSON）
│   ├─ GuidePage      （RecoveryGuide）     │                │   ├─ FileScanner / RansomwareIdentifier
│   └─ AboutPage      （静态文本）          ─┘                │   ├─ Engines（IFileDecryptEngine / IKeyRecoveryEngine）
│  Services/PickerService（文件选择器）                       │   └─ DecryptService / ReportExporter / RecoveryGuide
└────────────────────────────────────────────────────────────┘
┌────────────────────────────────────────────────────────────┐
│  OpenUnlocker.Cli  (net8.0, 程序集名 ou, 单文件 ou.exe)     │──► 直接调用 OpenUnlocker.Core
│  version / engines / families / methods / guide             │
│  scan（导出 md/json 报告）/ decrypt（批量）/ recover        │
└────────────────────────────────────────────────────────────┘
```

## 1. OpenUnlocker.Core

不依赖任何 UI 或 Windows API（仅用 `System.Security.Cryptography`、`System.Text.Json`、`System.IO`），目标框架 `net8.0`。

### 模型（`Models/`）

- 参考资料：`docs/RESOURCES.md`（174 项索引）与 `docs/references/`（资料汇编 docx 与 CSV 原文）为特征库与方法库的来源说明，不参与编译。
- `RansomwareFamily`：特征库中的家族条目——`Id / Name / Aliases / FirstSeen / Extensions / NoteNames / NoteMarkers / Algorithm / Status / Engine / Tool / Url / Notes`；
- `EncryptionMethod`：加密方案分类——`Id / Name / Scheme / Attack / Families / Engine / Notes`（另带 `xref` 中供 XAML 直接绑定的 `AttackLine / FamiliesLine / EngineLine`）；
- `DecryptStatus`：`free / partial / key / none` 四个状态常量及中文标签（可免费解密 / 部分可解 / 需要专属密钥 / 暂无方案）；
- `ScanFinding / FamilyHit / ScanReport`：扫描输出；
- `EngineOption`（`Key / Label / DefaultValue / Choices / Help`，`IsChoice` 表示是否为下拉选项）、`EngineRequest`（`Key / Passphrase / KeyBlob / PrivateKeyText / KnownPlaintext / KnownCiphertext / CipherSample / Options`）、`EngineResult`（`Success / Message / Data / KeyOut / Confidence / ArtifactText`）。

### 特征库（`Database/`）

- `RansomwareDatabase.LoadDefault()` 读取程序集内嵌资源 `Data/ransomware-db.json`（v1.0.5：225 个家族、204 个去重扩展名特征、17 类方法）；`LoadFromJson(string)` / `LoadFromFile(path)` 用于自定义或更新特征库；
- `FindById(id)` 按 ID 查找家族，`FindByExtension(ext)` 大小写不敏感并自动统一前导点；
- `MatchNote(fileName, content)`：勒索信文件名支持 `*` / `?` 通配；`GenericNoteNames`（`readme.txt`、`info.txt` 等）不单凭文件名命中，需内容包含 `noteMarkers` 才匹配，以降低误报；
- 构建时同时生成扩展名索引（`ExtensionCount`）。

### 检测与扫描（`Detection/`、`Scanning/`）

- `RansomwareIdentifier`：根据扩展名 / 勒索信匹配结果生成 `ScanFinding` 与按家族聚合的 `FamilyHit`（文件数、总字节、扩展名集合、样本路径、算法、状态、推荐工具）；
- `FileScanner.Scan(root, ScanOptions)`：只读递归遍历（含隐藏与系统属性文件），统计检查的文件数与字节数，通过 `OnProgress` 汇报进度，支持 `MaxFindings / MaxNoteReadBytes / MaxDepth / CancellationToken`。不创建、不修改、不删除任何文件。

### 引擎（`Engines/`）

- 契约：`IFileDecryptEngine { Id, Name, Category, Description, NeedsKeyMaterial, Options, Decrypt(byte[], EngineRequest) → EngineResult }` 与 `IKeyRecoveryEngine { Id, Name, Description, Options, Recover(byte[] material, EngineRequest) → EngineResult }`；
- `EngineCatalog`：集中注册全部引擎（7 个文件型 + 3 个密钥恢复）并提供 `FindFileEngine(id)` / `FindKeyEngine(id)`；`FindFileEngine` 兼容旧 ID 别名（`xor-bruteforce` → `shortkey-bruteforce`）；
- 公共原语：
  - `CryptoPrimitives`：`Derivations`（raw / md5 / sha1 / sha256 / sha384 / sha512 / pbkdf2-sha1 / pbkdf2-sha256 / pbkdf2-sha512）、`DeriveKey`、`ApplyKeystream(data, keystream, mode=xor|add|sub, repeat)`；
  - `FileSignatureInspector`：47 条魔数签名（PDF、PNG、JPEG/JPEG2000、GIF、ZIP/OOXML、RAR、7Z、GZIP、BZIP2、XZ、ZSTD、OLE、RTF、SQLite、MZ、ELF、WASM、Java Class、LNK、PST、EVTX、CHM、PCAP、FLAC、OGG、MP3/ID3、MKV/WebM、PEM、REG、AVIF/HEIC/MOV、WebP 等）结合可打印文本比例给“解密结果看起来像什么文件”打分；`StrongScore` 仅对 ≥4 字节魔数、`ftyp`、高可信文本给出高分，`key-search` 用它抑制误报；弱魔数（<4 字节）基础分降至 0.80 + 0.12×比例；`LooksPlausiblePrefix`（`Score` 命中集合的超集，含 UTF-16 BOM）供短密钥暴力破解在完整解密前快速预筛；`PrintableRatio` 做合法 ASCII / UTF-8 校验；
  - `Hex`：`ToHex / Parse（允许空格与 0x 前缀）/ FromBase64 / Utf8`；`ByteOps`：大端自增、熵等；
- 文件型引擎：
  - `XorBruteForceEngine`（`shortkey-bruteforce`）：1–3 字节 XOR/ADD/SUB 暴破，`mode=auto|xor|add|sub`、`maxKeyLength=1|2|3`（默认 2）、`minScore`；3 字节使用 `Parallel.For(256)` 按首字节并行 + `LooksPlausiblePrefix` 预筛 + 高置信分数（0.985）提前停止；
  - `KeystreamRecoveryEngine`：已知明文密钥流恢复，`mode` 支持 `xor/add/sub/auto`；
  - `XorKeyedEngine`：`xor-keyed`；
  - `AesKeyEngine`：`aes-key`，含 `AesEcbDecrypt / AesCbcDecrypt / AesCfb128Decrypt / AesCtrCrypt`，`preset`（custom / hiddentear）、`saltFormat`（hex / base64）；
  - `Rc4KeyEngine`：`rc4-key`（内部 `Rc4Crypt`）；
  - `StreamCipherEngine`（`stream-cipher-key`）：ChaCha20 / XChaCha20（HChaCha20 派生子密钥）/ Salsa20，公开 `ChaCha20Xor`、`Salsa20Xor`；
  - `XteaEngine`（`xtea-key`）：TEA / XTEA（ECB / CBC、32/64 轮、大小端字序、PKCS7/none/zero、IV）、XXTEA（整文件变长分组）；
- 密钥恢复引擎：`KeySearchEngine`（`cipherLayout` 支持 raw / iv-prefix / iv-suffix）、`RsaKeyUnwrapEngine`（`padding=auto` 依次尝试 PKCS#1 v1.5 → OAEP-SHA1 → OAEP-SHA256 → OAEP-SHA512；私钥支持 PEM 或 Hex / Base64 DER）、`PemExtractEngine`；
- 各引擎参数详见 [DECRYPTION-METHODS.md](DECRYPTION-METHODS.md)。

### 服务（`Services/`）

- `DecryptService.Run(DecryptJob)`：批量处理文件列表并写输出；输出路径规则（`BuildOutputPath`）：
  1. 输出目录 = `OutputDirectory`（若指定）否则为输入文件所在目录；带 `BaseDirectory` 时保留相对子目录结构（防目录穿越）；
  2. 最多剥离 4 层特征库已知的勒索扩展名；
  3. 若目标等于输入文件，或目标已存在：在扩展名前插入 `.restored`、`.restored2`…（上限 9999，最后兜底加 GUID）；
  4. 写出失败、读失败、超限（`MaxFileSizeMb`，默认 1024）分别计入 failed / skipped，绝不抛出中断整批（仅 `OperationCanceledException` 透传）；
  5. 仅当 `DeleteEncryptedOnSuccess=true` 且成功写出后才尝试删除输入文件（删除失败静默保留原件）；
  6. **并行执行**：`MaxDegreeOfParallelism`（默认 1 = 串行；CLI 默认取 CPU 核数；WinUI 默认 `CPU 核数 / 2` 限定 1–8）。`>1` 时用 `Parallel.For` 并发执行，输出文件在写出阶段加锁并二次检查重名（同名输入如 `a/b/same.pdf` 与 `c/same.pdf` 会得到 `same.restored.pdf`、`same.restored2.pdf`，互不覆盖）；`Items` 始终按输入顺序排列；进度回调可能并发触发；取消令牌会尽快停止并抛出 `OperationCanceledException`。
- `ReportExporter`：`ToMarkdown(ScanReport)` / `ToJson(ScanReport)`，扫描报告导出（中文不转义、Markdown 表格转义 `|`、加密文件清单最多 500 行）。
- `RecoveryGuide`：`GeneralSteps`（8 条通用步骤）与 `DescribeFamily(family)`（按家族生成处置文本）。

## 2. OpenUnlocker.App（WinUI 3）

- **非打包、自包含**：`WindowsPackageType=None`、`WindowsAppSDKSelfContained=true`、`SelfContained=true`，支持 `x86 / x64 / ARM64`（`Platforms` + `RuntimeIdentifiers`）。无需安装 Windows App Runtime 即可直接运行 `OpenUnlocker.exe`。
- **窗口**：`MainWindow` 顶部自定义标题栏（`ExtendsContentIntoTitleBar` + `SetTitleBar`，`AppTitleBar`），左侧 `NavigationView` 六项：扫描 `NavScan`、解密 `NavDecrypt`、库 `NavDatabase`、方法 `NavMethods`、指南 `NavGuide`、关于 `NavAbout`；`Frame` 承载 `Pages/*Page`。窗口初始尺寸 1220×820（`AppWindow.Resize`，异常时忽略）。
- **主题资源**（`App.xaml`）：`XamlControlsResources` + 品牌色 `BrandBlueBrush (#2563EB)`、`DangerBrush (#DC2626)`、`CardStrokeBrush (#22808080)`；界面全部使用 `ThemeResource` 系统画刷，自动适配浅色 / 深色。
- **MVVM**：
  - `ObservableObject`：`Set` + `OnPropertyChanged`；
  - ViewModel 均为普通类（不依赖 WinUI 窗口），由页面作为字段/属性持有并通过 `x:Bind` 绑定（`Mode=OneWay/TwoWay`，`UpdateSourceTrigger=PropertyChanged`）；
  - `ScanViewModel`：扫描状态机 + `Progress<T>` 回报进度；结果最多展示 3000 条明细；
  - `DecryptViewModel`：引擎选择、密钥材料解析（hex/base64/utf8）、已知明文对与样本读取（文件头 4 KB / 512 字节）、密钥恢复与自动切换（`aes-key` 或 `shortkey-bruteforce` 恢复出 16/24/32 字节密钥时切换到 `aes-key`）、`Task.Run` 执行并行批处理（`DecryptJob.MaxDegreeOfParallelism = Clamp(CPU 核数 / 2, 1, 8)`）并回传 `DecryptProgress`；
  - `DatabaseViewModel`：预构建 `SearchIndex` 全文搜索 + 状态筛选 + 排序（free > partial > key > none）；
  - `ItemViewModels.cs`：`FamilyGroupVM / FindingVM / EngineChoiceVM / DecryptItemVM / FamilyItemVM / EngineInfoVM` 与 `Format.Size`。
- **动态参数表单**（`DecryptPage`）：切换引擎时按 `engine.Options` 重建控件（`Choices` 非空 → `ComboBox`，否则 `TextBox`，附 `Help`）；`_optionGetters` 以 `"file:" + key` / `"key:" + key` 提供给 ViewModel 的 `OptionProvider`，ViewModel 无需知道任何具体控件。v1.0.3 的新引擎与选项（`stream-cipher-key`、`xtea-key`、`preset`、`saltFormat` 等）因此无需修改 XAML 即自动显示。
- **文件选择器**（`PickerService`）：`PickFolderAsync` / `PickFilesAsync(multiple)`，使用 `WinRT.Interop.WindowNative.GetWindowHandle` + `InitializeWithWindow` 绑定到主窗口。
- **页面结构**：
  - `ScanPage`：路径输入 + 浏览 + 开始扫描 → 进度 / 摘要 `InfoBar` / 建议 → 左右两栏（识别出的家族列表 + 发现明细列表）；
  - `DecryptPage`：五段卡片（① 文件引擎与密钥 ② 已知明文对 ③ 密钥恢复 ④ 待解密文件 ⑤ 输出与执行）；
  - `DatabasePage`：搜索框 + 状态下拉 + 左侧家族列表 + 右侧详情面板（未选中时显示空态提示）；
  - `MethodsPage`：17 类方法列表（10 类加密方案 + 7 类按攻击面归纳的获取/恢复方法）+ 文件引擎列表（7 个）+ 密钥恢复引擎列表（3 个）；
  - `GuidePage`：警告 `InfoBar` + 8 步流程时间线 + 外部资源卡片；
  - `AboutPage`：版本（动态读取程序集版本，当前 1.0.5）/ 许可 / 仓库 / 功能速览 / 资料来源 / 免责声明。

## 3. OpenUnlocker.Cli（命令行工具）

- 工程：`src/OpenUnlocker.Cli/OpenUnlocker.Cli.csproj`，`net8.0`，`AssemblyName=ou`，引用 `OpenUnlocker.Core`；发布为 `win-x64` 自包含单文件 `ou.exe`。
- `Program.cs` 命令：`version / engines [--json] / families [--status] [--search] [--json] / methods [--json] / guide [家族ID] / scan <路径> [--out md|json] [--json] [--no-recursive] / decrypt <引擎ID> [--key] [--key-format] [--set k=v]... [--out] [--base-dir] [--keep-ext] [--delete] [--jobs N] [--json] / recover <引擎ID> <材料> [--private-key 文本|@文件] [--sample] [--plaintext 文本|@文件] [--set k=v]... / help`。
- `CliArgs`：解析 `--flag`、`--key value`、`--set k=v`（可重复）与 `--` 之后的位置参数；用法错误抛 `UsageException` → 退出码 2；运行期错误 → 1。

## 4. 测试（`tests/OpenUnlocker.Core.Tests`）

xUnit（2.9.2）+ Microsoft.NET.Test.Sdk（17.11.1），共 108 个用例，分五个文件：

- `EngineTests.cs`：特征库完整性、扩展名/勒索信匹配、通用文件名不误报；`FileSignatureInspector`；`key-search`（AES/RC4、raw 与 iv-prefix）、`rsa-unwrap`（PKCS#1 / OAEP）、`pem-extract`；
- `CryptoEngineTests.cs`：AES 各模式与派生、RC4 标准向量与 drop、XOR 暴破（1/2 字节）、已知明文密钥流恢复（xor/add/sub）、`xor-keyed`；
- `V104RegressionTests.cs`（v1.0.4 新增）：短密钥暴破 `minScore` 校验与失败模式提示、`xor-keyed` 非法 `mode`、AES/XTEA 非法枚举参数、12 字节 nonce 计数器上限、`key-search` 提示长于样本（AES/RC4）与非法 `algorithms`、全零开头 ISO 预筛、单文件扫描、通用文件名勒索信内容标记识别、并行解密进度回调串行化、特征库引擎 ID / 扩展名一致性与报告反引号转义；
- `V103EngineTests.cs`（v1.0.3 新增）：`shortkey-bruteforce`（auto / 3 字节 XOR / SUB / 评分 / 别名）、`stream-cipher-key`（ChaCha20 / XChaCha20 / Salsa20 向量、计数器、派生）、`xtea-key`（XTEA / TEA / CBC 大端 64 轮 / XXTEA）、AES 预设与 Base64 盐 / 新 KDF、RSA 自动填充与 Base64 DER、`key-search` iv-suffix、47 条魔数签名与短密钥预筛、`ReportExporter`；
- `ServiceTests.cs`：`DecryptService`（不覆盖、`.restored` 命名、剥离扩展名、统计、并行与同名冲突、取消）、`FileScanner`（隐藏文件 / 只读 / 识别加密文件与勒索信）、`RecoveryGuide`。

## 5. CI

`.github/workflows/build.yml` 在 `windows-latest` 上：checkout → setup-dotnet 8 → `dotnet test` 运行 Core 测试（108 项）→ `dotnet build` / `dotnet publish` 发布命令行（`win-x64` 自包含单文件 `cli-out/ou.exe`）→ 冒烟测试（`ou version` / `ou engines`）→ 上传 `OpenUnlocker-cli-win-x64` 制品 → `microsoft/setup-msbuild` → `msbuild OpenUnlocker.App.csproj /restore /p:Configuration=Release /p:Platform=x64 /p:WindowsAppSDKSelfContained=true` 构建 WinUI 3 应用 → 上传 `OpenUnlocker-win-x64` 构建产物 artifact（非打包自包含，含 `OpenUnlocker.exe` 及 Windows App SDK 运行时）。