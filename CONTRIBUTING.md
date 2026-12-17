# 贡献指南

感谢你愿意为 OpenUnlocker 做出贡献！这是一个面向勒索软件受害者的开源工具，我们欢迎以下类型的贡献：

- 新增 / 修正勒索软件家族特征（扩展名、勒索信文件名、内容标记、算法、状态、免费工具链接）；
- 新增解密引擎（实现 `IFileDecryptEngine` 或 `IKeyRecoveryEngine`）；
- 修复 Bug、改进界面与可访问性、补充文档与测试。

## 开发环境

- .NET 8 SDK（跨平台即可编译运行 `OpenUnlocker.Core` 与测试）；
- 构建 WinUI 3 应用：Windows 10 1809+，Visual Studio 2022 17.8+ 或 .NET 8 SDK + Windows App SDK 1.6。

```powershell
dotnet test tests\OpenUnlocker.Core.Tests\OpenUnlocker.Core.Tests.csproj -c Release
dotnet build src\OpenUnlocker.App\OpenUnlocker.App.csproj -c Release -p:Platform=x64
```

提交前请确保全部测试通过；涉及界面的改动请在 Windows 上实际启动验证（浅色 / 深色主题各看一次）。

## 新增 / 修改家族特征

特征库位于 `src/OpenUnlocker.Core/Data/ransomware-db.json`。新增一个条目请遵循现有字段：

| 字段 | 必填 | 说明 |
| --- | --- | --- |
| `id` | 是 | 小写短横线 ID，全局唯一，如 `stop-djvu` |
| `name` | 是 | 展示名称 |
| `aliases` | 否 | 别名数组 |
| `firstSeen` | 否 | 首次出现时间（`YYYY-MM`） |
| `extensions` | 否 | 加密扩展名数组，统一小写并带前导点，如 `.locky`；**避免过于通用的扩展名** |
| `noteNames` | 否 | 勒索信文件名，支持 `*` / `?` 通配，如 `HOW_TO_DECRYPT*.txt` |
| `noteMarkers` | 否 | 勒索信内容中的小写特征短语；**不要写 `bitcoin`、`your files are encrypted` 等过于通用的词**，否则会大面积误报 |
| `algorithm` | 是 | 加密算法简述 |
| `status` | 是 | `free` / `partial` / `key` / `none` 之一（见下） |
| `engine` | 否 | 对应内置引擎 ID 或 `external(...)` 说明 |
| `tool` / `url` | 否 | 推荐免费工具名称与 **可访问** 的官方链接 |
| `notes` | 否 | 处置建议、限定条件（如“仅 t1 结尾 ID 可解”） |

状态取值：

- `free`：已公开主密钥或算法弱点，可免费解密；
- `partial`：仅部分变种 / 条件下的文件可恢复；
- `key`：现代强加密，需专属私钥 / 会话密钥（内存取证、私钥泄露等）；
- `none`：暂无公开方案。

修改后运行 `dotnet test`，特征库完整性测试会检查 JSON 结构、必填字段与计数。请在 Pull Request 中附上信息来源链接，并说明链接可访问。

## 新增解密引擎

1. 在 `src/OpenUnlocker.Core/Engines/` 新建类，实现：

```csharp
public interface IFileDecryptEngine
{
    string Id { get; }
    string Name { get; }
    string Category { get; }
    string Description { get; }
    bool NeedsKeyMaterial { get; }
    IReadOnlyList<EngineOption> Options { get; }
    EngineResult Decrypt(byte[] data, EngineRequest request);
}
```

  或密钥恢复引擎 `IKeyRecoveryEngine`（`Recover(byte[] material, EngineRequest request)`）。

2. 在 `EngineCatalog` 的 `FileEnginesArray` / `KeyEnginesArray` 中注册；
3. 在 `tests/OpenUnlocker.Core.Tests/` 中添加至少一个往返测试（用你的引擎/对照实现加密样本 → 解密 → 断言明文相等）与一个失败路径测试；
4. 在 `docs/DECRYPTION-METHODS.md` 补充参数表与适用场景；界面会自动按 `Options` 生成参数表单，无需修改 XAML。

约定：

- 不要抛出未捕获异常来表达“解密失败”——返回 `EngineResult.Fail("原因")`；
- 大输入在 `KeySearchEngine` 之类的引擎中要尊重 `maxScanMb / step` 等上限参数；
- 不引入任何网络访问；不写注册表；不修改用户输入文件。

## 代码风格

- C# 12 / .NET 8，`Nullable=enable`，`ImplicitUsings=enable`；
- 文件范围命名空间（`namespace X;`）；
- 公共类型与成员写中文 XML 摘要或行内注释，界面文案统一简体中文；
- 提交信息建议：`feat: ...` / `fix: ...` / `docs: ...` / `test: ...` / `chore: ...`。

## 许可

提交贡献即表示你同意以 **AGPL-3.0** 协议发布你的贡献，并确认你拥有相应的版权或授权。