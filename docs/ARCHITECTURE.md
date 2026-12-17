# 架构说明

OpenUnlocker 由两个项目加一组测试组成，核心逻辑与界面严格分离，使 95% 的代码可以在没有 Windows 的机器上编译和测试。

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
│  Services/PickerService（文件选择器）                       │   └─ DecryptService / RecoveryGuide
└────────────────────────────────────────────────────────────┘
```

## 1. OpenUnlocker.Core

不依赖任何 UI 或 Windows API（仅用 `System.Security.Cryptography`、`System.Text.Json`、`System.IO`），目标框架 `net8.0`。

### 模型（`Models/`）

- 参考资料：`docs/RESOURCES.md`（144 项索引）与 `docs/references/`（资料汇编 docx 与 CSV 原文）为特征库与方法库的来源说明，不参与编译。
- `RansomwareFamily`：特征库中的家族条目——`Id / Name / Aliases / FirstSeen / Extensions / NoteNames / NoteMarkers / Algorithm / Status / Engine / Tool / Url / Notes`；
- `EncryptionMethod`：加密方案分类——`Id / Name / Scheme / Attack / Families / Engine / Notes`（另带 `xref` 中供 XAML 直接绑定的 `AttackLine / FamiliesLine / EngineLine`）；
- `DecryptStatus`：`free / partial / key / none` 四个状态常量及中文标签（可免费解密 / 部分可解 / 需要专属密钥 / 暂无方案）；
- `ScanFinding / FamilyHit / ScanReport`：扫描输出；
- `EngineOption`（`Key / Label / DefaultValue / Choices / Help`，`IsChoice` 表示是否为下拉选项）、`EngineRequest`（`Key / Passphrase / KeyBlob / PrivateKeyText / KnownPlaintext / KnownCiphertext / CipherSample / Options`）、`EngineResult`（`Success / Message / Data / KeyOut / Confidence / ArtifactText`）。

### 特征库（`Database/`）

- `RansomwareDatabase.LoadDefault()` 读取程序集内嵌资源 `Data/ransomware-db.json`；`LoadFromJson(string)` / `LoadFromFile(path)` 用于自定义或更新特征库；
- `FindByExtension(ext)`：大小写不敏感，自动统一前导点；
- `MatchNote(fileName, content)`：勒索信文件名支持 `*` / `?` 通配；`GenericNoteNames`（`readme.txt`、`info.txt` 等）不单凭文件名命中，需内容包含 `noteMarkers` 才匹配，以降低误报；
- 构建时同时生成扩展名索引（`ExtensionCount`）。

### 检测与扫描（`Detection/`、`Scanning/`）

- `RansomwareIdentifier`：根据扩展名 / 勒索信匹配结果生成 `ScanFinding` 与按家族聚合的 `FamilyHit`（文件数、总字节、扩展名集合、样本路径、算法、状态、推荐工具）；
- `FileScanner.Scan(root, ScanOptions)`：只读递归遍历（含隐藏与系统属性文件），统计检查的文件数与字节数，通过 `OnProgress` 汇报进度，支持 `MaxFindings / MaxNoteReadBytes / MaxDepth / CancellationToken`。不创建、不修改、不删除任何文件。

### 引擎（`Engines/`）

- 契约：`IFileDecryptEngine { Id, Name, Category, Description, NeedsKeyMaterial, Options, Decrypt(byte[], EngineRequest) → EngineResult }` 与 `IKeyRecoveryEngine { Id, Name, Description, Options, Recover(byte[] material, EngineRequest) → EngineResult }`；
- `EngineCatalog`：集中注册全部引擎并提供 `FindFileEngine(id)` / `FindKeyEngine(id)`；
- 公共原语：
  - `CryptoPrimitives`：`Derivations`（raw / md5 / sha1 / sha256 / sha512 / pbkdf2-sha1 / pbkdf2-sha256）、`DeriveKey`、`ApplyKeystream(data, keystream, mode=xor|add|sub, repeat)`；
  - `FileSignatureInspector`：依据魔数与文件结构给“解密结果看起来像什么文件”打分；`StrongScore` 仅对 ≥4 字节魔数、`ftyp`、高可信文本给出高分，`key-search` 用它抑制误报；`PrintableRatio` 做合法 ASCII / UTF-8 校验；
  - `Hex`：`ToHex / Parse（允许空格与 0x 前缀）/ FromBase64 / Utf8`；`ByteOps`：大端自增、熵等；
- 文件型引擎：`XorBruteForceEngine`、`KeystreamRecoveryEngine`、`XorKeyedEngine`、`AesKeyEngine`（内部 `AesEcbDecrypt / AesCbcDecrypt / AesCfb128Decrypt / AesCtrCrypt`）、`Rc4KeyEngine`（内部 `Rc4Crypt`）；
- 密钥恢复引擎：`KeySearchEngine`、`RsaKeyUnwrapEngine`、`PemExtractEngine`；
- 各引擎参数详见 [DECRYPTION-METHODS.md](DECRYPTION-METHODS.md)。

### 服务（`Services/`）

- `DecryptService.Run(DecryptJob)`：顺序处理文件列表，逐个调用引擎并写输出；输出路径规则（`BuildOutputPath`）：
  1. 输出目录 = `OutputDirectory`（若指定）否则为输入文件所在目录；带 `BaseDirectory` 时保留相对子目录结构（防目录穿越）；
  2. 最多剥离 4 层特征库已知的勒索扩展名；
  3. 若目标等于输入文件，或目标已存在：在扩展名前插入 `.restored`、`.restored2`…（上限 9999，最后兜底加 GUID）；
  4. 写出失败、读失败、超限（`MaxFileSizeMb`，默认 1024）分别计入 failed / skipped，绝不抛出中断整批（仅 `OperationCanceledException` 透传）；
  5. 仅当 `DeleteEncryptedOnSuccess=true` 且成功写出后才尝试删除输入文件（删除失败静默保留原件）。
- `RecoveryGuide`：`GeneralSteps`（8 条通用步骤）与 `DescribeFamily(family)`（按家族生成处置文本）。

## 2. OpenUnlocker.App（WinUI 3）

- **非打包、自包含**：`WindowsPackageType=None`、`WindowsAppSDKSelfContained=true`、`SelfContained=true`，支持 `x86 / x64 / ARM64`（`Platforms` + `RuntimeIdentifiers`）。无需安装 Windows App Runtime 即可直接运行 `OpenUnlocker.exe`。
- **窗口**：`MainWindow` 顶部自定义标题栏（`ExtendsContentIntoTitleBar` + `SetTitleBar`，`AppTitleBar`），左侧 `NavigationView` 六项：扫描 `NavScan`、解密 `NavDecrypt`、库 `NavDatabase`、方法 `NavMethods`、指南 `NavGuide`、关于 `NavAbout`；`Frame` 承载 `Pages/*Page`。窗口初始尺寸 1220×820（`AppWindow.Resize`，异常时忽略）。
- **主题资源**（`App.xaml`）：`XamlControlsResources` + 品牌色 `BrandBlueBrush (#2563EB)`、`DangerBrush (#DC2626)`、`CardStrokeBrush (#22808080)`；界面全部使用 `ThemeResource` 系统画刷，自动适配浅色 / 深色。
- **MVVM**：
  - `ObservableObject`：`Set` + `OnPropertyChanged`；
  - ViewModel 均为普通类（不依赖 WinUI 窗口），由页面作为字段/属性持有并通过 `x:Bind` 绑定（`Mode=OneWay/TwoWay`，`UpdateSourceTrigger=PropertyChanged`）；
  - `ScanViewModel`：扫描状态机 + `Progress<T>` 回报进度；结果最多展示 3000 条明细；
  - `DecryptViewModel`：引擎选择、密钥材料解析（hex/base64/utf8）、已知明文对与样本读取（文件头 4 KB / 512 字节）、密钥恢复与自动切换、`Task.Run` 执行批处理并回传 `DecryptProgress`；
  - `DatabaseViewModel`：预构建 `SearchIndex` 全文搜索 + 状态筛选 + 排序（free > partial > key > none）；
  - `ItemViewModels.cs`：`FamilyGroupVM / FindingVM / EngineChoiceVM / DecryptItemVM / FamilyItemVM / EngineInfoVM` 与 `Format.Size`。
- **动态参数表单**（`DecryptPage`）：切换引擎时按 `engine.Options` 重建控件（`Choices` 非空 → `ComboBox`，否则 `TextBox`，附 `Help`）；`_optionGetters` 以 `"file:" + key` / `"key:" + key` 提供给 ViewModel 的 `OptionProvider`，ViewModel 无需知道任何具体控件。
- **文件选择器**（`PickerService`）：`PickFolderAsync` / `PickFilesAsync(multiple)`，使用 `WinRT.Interop.WindowNative.GetWindowHandle` + `InitializeWithWindow` 绑定到主窗口。
- **页面结构**：
  - `ScanPage`：路径输入 + 浏览 + 开始扫描 → 进度 / 摘要 `InfoBar` / 建议 → 左右两栏（识别出的家族列表 + 发现明细列表）；
  - `DecryptPage`：五段卡片（① 文件引擎与密钥 ② 已知明文对 ③ 密钥恢复 ④ 待解密文件 ⑤ 输出与执行）；
  - `DatabasePage`：搜索框 + 状态下拉 + 左侧家族列表 + 右侧详情面板（未选中时显示空态提示）；
  - `MethodsPage`：16 类方法列表（10 类加密方案 + 6 类按攻击面归纳的获取/恢复方法）+ 文件引擎列表 + 密钥恢复引擎列表；
  - `GuidePage`：警告 `InfoBar` + 8 步流程时间线 + 外部资源卡片；
  - `AboutPage`：版本 / 许可 / 仓库 / 功能速览 / 资料来源 / 免责声明。

## 3. 测试（`tests/OpenUnlocker.Core.Tests`）

xUnit（2.9.2）+ Microsoft.NET.Test.Sdk（17.11.1），共 57 个用例，分三个文件：

- `EngineTests.cs`：特征库完整性、扩展名/勒索信匹配、通用文件名不误报；`FileSignatureInspector`；`key-search`（AES/RC4、raw 与 iv-prefix）、`rsa-unwrap`（PKCS#1 / OAEP）、`pem-extract`；
- `CryptoEngineTests.cs`：AES 各模式与派生、RC4 标准向量与 drop、XOR 暴破（1/2 字节）、已知明文密钥流恢复（xor/add/sub）、`xor-keyed`；
- `ServiceTests.cs`：`DecryptService`（不覆盖、`.restored` 命名、剥离扩展名、统计）、`FileScanner`（隐藏文件 / 只读 / 识别加密文件与勒索信）、`RecoveryGuide`。

## 4. CI

`.github/workflows/build.yml` 在 `windows-latest` 上：checkout → setup-dotnet 8 → `dotnet test` 运行 Core 测试 → `microsoft/setup-msbuild` → `msbuild OpenUnlocker.App.csproj /restore /p:Configuration=Release /p:Platform=x64 /p:WindowsAppSDKSelfContained=true` 构建 WinUI 3 应用 → 上传 `OpenUnlocker-win-x64` 构建产物 artifact（非打包自包含，含 `OpenUnlocker.exe` 及 Windows App SDK 运行时）。