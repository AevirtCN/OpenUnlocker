// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using OpenUnlocker.Core.Database;
using OpenUnlocker.Core.Engines;
using OpenUnlocker.Core.Models;
using OpenUnlocker.Core.Scanning;
using OpenUnlocker.Core.Services;
using OpenUnlocker.Core.Util;

namespace OpenUnlocker.Cli;

internal static class Program
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        try
        {
            if (args.Length == 0 || args[0] is "-h" or "--help" or "help") { PrintHelp(); return 0; }
            var cmd = args[0].ToLowerInvariant();
            var rest = args.Skip(1).ToArray();
            return cmd switch
            {
                "version" or "--version" or "-v" => CmdVersion(),
                "engines" => CmdEngines(rest),
                "families" => CmdFamilies(rest),
                "methods" => CmdMethods(rest),
                "guide" => CmdGuide(rest),
                "scan" => CmdScan(rest),
                "decrypt" => CmdDecrypt(rest),
                "recover" => CmdRecover(rest),
                _ => Unknown(cmd),
            };
        }
        catch (UsageException ex)
        {
            Console.Error.WriteLine("参数错误：" + ex.Message);
            Console.Error.WriteLine("运行 `ou --help` 查看用法。");
            return 2;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("错误：" + ex.Message);
            return 1;
        }
    }

    private static int Unknown(string cmd)
    {
        Console.Error.WriteLine($"未知命令：{cmd}");
        Console.Error.WriteLine("运行 `ou --help` 查看用法。");
        return 2;
    }

    // ───────────────────────────── 基础命令 ─────────────────────────────

    private static int CmdVersion()
    {
        var cli = Assembly.GetExecutingAssembly().GetName().Version;
        var core = typeof(EngineCatalog).Assembly.GetName().Version;
        Console.WriteLine($"OpenUnlocker CLI v{cli?.Major}.{cli?.Minor}.{cli?.Build}（核心库 v{core?.Major}.{core?.Minor}.{core?.Build}）");
        Console.WriteLine("AGPL-3.0-only · https://github.com/AevirtCN/OpenUnlocker");
        return 0;
    }

    private static int CmdEngines(string[] args)
    {
        var a = CliArgs.Parse(args, new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "json" });
        if (a.Has("json"))
        {
            var payload = new
            {
                fileEngines = EngineCatalog.FileEngines.Select(e => new
                {
                    id = e.Id, name = e.Name, category = e.Category, needsKeyMaterial = e.NeedsKeyMaterial, description = e.Description,
                    options = e.Options.Select(DescribeOption),
                }),
                keyEngines = EngineCatalog.KeyEngines.Select(e => new
                {
                    id = e.Id, name = e.Name, description = e.Description,
                    options = e.Options.Select(DescribeOption),
                }),
            };
            Console.WriteLine(JsonSerializer.Serialize(payload, JsonOptions));
            return 0;
        }

        Console.WriteLine($"文件型解密引擎（{EngineCatalog.FileEngines.Count} 个）");
        foreach (var e in EngineCatalog.FileEngines)
        {
            Console.WriteLine($"  {e.Id,-20} {e.Name}  [{e.Category}{(e.NeedsKeyMaterial ? "，需要密钥" : "，无需密钥")}]");
            Console.WriteLine($"  {"",-20} {e.Description}");
            foreach (var o in e.Options) PrintOption(o);
        }
        Console.WriteLine();
        Console.WriteLine($"密钥恢复引擎（{EngineCatalog.KeyEngines.Count} 个）");
        foreach (var e in EngineCatalog.KeyEngines)
        {
            Console.WriteLine($"  {e.Id,-20} {e.Name}");
            Console.WriteLine($"  {"",-20} {e.Description}");
            foreach (var o in e.Options) PrintOption(o);
        }
        return 0;
    }

    private static object DescribeOption(EngineOption o) => new
    {
        key = o.Key, label = o.Label, defaultValue = o.DefaultValue, choices = o.Choices, help = o.Help,
    };

    private static void PrintOption(EngineOption o)
    {
        var choices = o.IsChoice ? $" [{string.Join("|", o.Choices)}]" : "";
        var help = string.IsNullOrEmpty(o.Help) ? "" : " — " + o.Help;
        Console.WriteLine($"  {"",22} --set {o.Key}=<v>  默认 {o.DefaultValue}{choices}{help}  （{o.Label}）");
    }

    private static int CmdFamilies(string[] args)
    {
        var a = CliArgs.Parse(args, new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "json" });
        var db = RansomwareDatabase.LoadDefault();
        IEnumerable<RansomwareFamily> list = db.Families;
        var status = a.Get("status");
        if (!string.IsNullOrEmpty(status)) list = list.Where(f => string.Equals(f.Status, status, StringComparison.OrdinalIgnoreCase));
        var search = a.Get("search");
        if (!string.IsNullOrEmpty(search))
        {
            list = list.Where(f => f.Name.Contains(search, StringComparison.OrdinalIgnoreCase) || f.Id.Contains(search, StringComparison.OrdinalIgnoreCase)
                                   || f.Aliases.Any(al => al.Contains(search, StringComparison.OrdinalIgnoreCase))
                                   || f.Extensions.Any(ex => ex.Contains(search, StringComparison.OrdinalIgnoreCase)));
        }
        var families = list.ToList();

        if (a.Has("json"))
        {
            Console.WriteLine(JsonSerializer.Serialize(families, JsonOptions));
            return 0;
        }

        Console.WriteLine($"OpenUnlocker 勒索软件特征库（更新于 {db.Updated}，共 {db.Families.Count} 个家族 / {db.ExtensionCount} 个扩展名，当前筛选 {families.Count} 个）");
        foreach (var f in families)
        {
            var tool = string.IsNullOrWhiteSpace(f.Tool) ? "" : $" → {f.Tool}";
            Console.WriteLine($"  {f.Id,-22} {DecryptStatus.Label(f.Status),-10} {f.Name}{tool}");
            if (f.Extensions.Count > 0) Console.WriteLine($"  {"",-22} 扩展名：{string.Join(" ", f.Extensions.Take(12))}{(f.Extensions.Count > 12 ? $" …共 {f.Extensions.Count} 个" : "")}");
        }
        return 0;
    }

    private static int CmdMethods(string[] args)
    {
        var a = CliArgs.Parse(args, new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "json" });
        var db = RansomwareDatabase.LoadDefault();
        if (a.Has("json")) { Console.WriteLine(JsonSerializer.Serialize(db.Methods, JsonOptions)); return 0; }

        Console.WriteLine($"OpenUnlocker 加密方法库（{db.Methods.Count} 类）");
        foreach (var m in db.Methods)
        {
            Console.WriteLine($"  {m.Id,-20} {m.Name}");
            Console.WriteLine($"  {"",-20} 方案：{m.Scheme}");
            Console.WriteLine($"  {"",-20} 解密思路：{m.Attack}");
            Console.WriteLine($"  {"",-20} 对应引擎：{m.Engine}");
            Console.WriteLine($"  {"",-20} 代表家族：{m.Families}");
        }
        return 0;
    }

    private static int CmdGuide(string[] args)
    {
        var a = CliArgs.Parse(args, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        var db = RansomwareDatabase.LoadDefault();
        RansomwareFamily? family = null;
        if (a.Positional.Count > 0)
        {
            var key = a.Positional[0];
            family = db.FindById(key) ?? db.Families.FirstOrDefault(f =>
                string.Equals(f.Name, key, StringComparison.OrdinalIgnoreCase) ||
                f.Aliases.Any(al => string.Equals(al, key, StringComparison.OrdinalIgnoreCase)));
            if (family == null)
            {
                Console.Error.WriteLine($"未找到家族：{key}（可用 `ou families --search <关键词>` 查找）");
                return 1;
            }
        }

        if (family != null)
        {
            Console.WriteLine($"家族：{family.Name}（{family.Id}）");
            Console.WriteLine($"首次出现：{family.FirstSeen} · 状态：{DecryptStatus.Label(family.Status)}");
            Console.WriteLine($"算法：{family.Algorithm}");
            if (!string.IsNullOrWhiteSpace(family.Tool)) Console.WriteLine($"推荐工具：{family.Tool}" + (string.IsNullOrWhiteSpace(family.Url) ? "" : $"（{family.Url}）"));
            Console.WriteLine();
            Console.WriteLine(RecoveryGuide.DescribeFamily(family));
            Console.WriteLine();
        }

        Console.WriteLine("通用应急步骤：");
        foreach (var s in RecoveryGuide.GeneralSteps)
        {
            Console.WriteLine($"  {s.Order}. {s.Title}");
            Console.WriteLine($"     {s.Body}");
        }
        return 0;
    }

    // ───────────────────────────── scan ─────────────────────────────

    private static int CmdScan(string[] args)
    {
        var a = CliArgs.Parse(args, new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "json", "no-recursive" });
        var root = a.Positional.Count > 0 ? a.Positional[0] : ".";
        if (!Directory.Exists(root) && !File.Exists(root)) throw new UsageException($"路径不存在：{root}");

        var db = RansomwareDatabase.LoadDefault();
        var scanner = new FileScanner(db);
        var report = scanner.Scan(root, new ScanOptions
        {
            Recursive = !a.Has("no-recursive"),
            MaxDepth = int.TryParse(a.Get("max-depth"), out var md) ? md : 32,
        });

        var outPath = a.Get("out");
        if (!string.IsNullOrEmpty(outPath))
        {
            var text = outPath.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ? ReportExporter.ToJson(report) : ReportExporter.ToMarkdown(report);
            var dir = Path.GetDirectoryName(Path.GetFullPath(outPath));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(outPath, text, new UTF8Encoding(false));
        }

        if (a.Has("json"))
        {
            Console.WriteLine(ReportExporter.ToJson(report));
            return 0;
        }

        Console.WriteLine($"OpenUnlocker 扫描：{report.RootPath}");
        Console.WriteLine($"检查 {report.FilesInspected:N0} 个文件（{FormatSize(report.BytesInspected)}），用时 {report.Elapsed.TotalSeconds:0.0} 秒");
        Console.WriteLine($"疑似加密文件 {report.EncryptedFileCount:N0} 个（{FormatSize(report.EncryptedBytes)}） · 勒索信 {report.NoteCount:N0} 个 · 识别家族 {report.Families.Count:N0} 个");
        foreach (var f in report.Families.OrderByDescending(f => f.FileCount))
        {
            var tool = string.IsNullOrWhiteSpace(f.Tool) ? "" : $" · 工具：{f.Tool}";
            Console.WriteLine($"  [{f.StatusLabel}] {f.FamilyName}：{f.FileCount} 个文件，{FormatSize(f.TotalBytes)}{tool}");
        }
        foreach (var note in report.Notes) Console.WriteLine($"  说明：{note}");
        if (!string.IsNullOrEmpty(outPath)) Console.WriteLine($"报告已写入：{Path.GetFullPath(outPath)}");
        return 0;
    }

    // ───────────────────────────── decrypt ─────────────────────────────

    private static int CmdDecrypt(string[] args)
    {
        var a = CliArgs.Parse(args, new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "json", "keep-ext", "delete" });
        if (a.Positional.Count == 0)
            throw new UsageException("用法：ou decrypt <引擎ID> [--key <密钥>] [--key-format hex|base64|utf8] [--set 选项=值]... [--out <输出目录>] <文件或目录>...");

        var engineId = a.Positional[0];
        var engine = EngineCatalog.FindFileEngine(engineId)
                     ?? throw new UsageException($"未知引擎：{engineId}。可用引擎：{string.Join(", ", EngineCatalog.FileEngines.Select(e => e.Id))}");

        var files = ExpandFiles(a.Positional.Skip(1)).ToList();
        if (files.Count == 0) throw new UsageException("没有可解密的文件（请提供文件路径或包含文件的目录）");

        var options = BuildOptions(engine.Options, a.Sets, engineId);

        byte[]? key = null;
        var keyText = a.Get("key");
        if (!string.IsNullOrEmpty(keyText))
        {
            // --key-format 优先；未指定时沿用引擎自身的 keyFormat 选项（如 xor-keyed 的 --set keyFormat=utf8）
            var format = (a.Get("key-format") ?? (options.TryGetValue("keyFormat", out var kf) ? kf : "hex") ?? "hex").ToLowerInvariant();
            key = format switch
            {
                "utf8" or "text" => Encoding.UTF8.GetBytes(keyText),
                "base64" => Hex.FromBase64(keyText),
                _ => Hex.Parse(keyText),
            };
            if (key == null || key.Length == 0) throw new UsageException($"密钥不是合法的 {format} 文本");
        }
        if (engine.NeedsKeyMaterial && key == null)
            throw new UsageException($"引擎 {engine.Id} 需要密钥：请用 --key 提供（默认按十六进制解析，可用 --key-format utf8/base64）");

        var request = new EngineRequest
        {
            Key = key,
            Passphrase = keyText,
            KnownPlaintext = ReadBytesOrText(a.Get("plaintext")),
            KnownCiphertext = ReadBytesOrText(a.Get("cipher")),
            Options = options,
        };

        var outputDir = a.Get("out") ?? Path.Combine(Directory.GetCurrentDirectory(), "OpenUnlocker_Restored");
        var jobs = int.TryParse(a.Get("jobs"), out var jn) ? Math.Max(1, jn) : Math.Max(1, Environment.ProcessorCount);
        var quiet = a.Has("json");

        var job = new DecryptJob
        {
            Files = files,
            BaseDirectory = a.Get("base-dir"),
            Engine = engine,
            EngineRequest = request,
            OutputDirectory = outputDir,
            DeleteEncryptedOnSuccess = a.Has("delete"),
            StripRansomwareExtension = !a.Has("keep-ext"),
            MaxDegreeOfParallelism = jobs,
            OnProgress = p =>
            {
                if (quiet) return;
                var status = p.Status switch { "ok" => "成功", "skipped" => "跳过", _ => "失败" };
                Console.WriteLine($"[{p.Index + 1}/{p.Total}] {status} {Path.GetFileName(p.SourcePath)}" +
                                  (p.Status == "ok" ? $" → {p.OutputPath}（{FormatSize(p.OutputBytes)}，置信度 {p.Confidence:0.00}）" : $"：{p.Message}"));
            },
        };

        var summary = new DecryptService(RansomwareDatabase.LoadDefault()).Run(job);

        if (quiet)
        {
            Console.WriteLine(JsonSerializer.Serialize(summary, JsonOptions));
        }
        else
        {
            Console.WriteLine($"完成：成功 {summary.Succeeded}，失败 {summary.Failed}，跳过 {summary.Skipped}；恢复 {FormatSize(summary.RestoredBytes)}，用时 {summary.Elapsed.TotalSeconds:0.0} 秒。");
            if (summary.Succeeded > 0) Console.WriteLine($"输出目录：{Path.GetFullPath(outputDir)}");
        }
        return summary.Failed == 0 && summary.Succeeded > 0 ? 0 : 1;
    }

    // ───────────────────────────── recover ─────────────────────────────

    private static int CmdRecover(string[] args)
    {
        var a = CliArgs.Parse(args, new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "json" });
        if (a.Positional.Count < 2)
            throw new UsageException("用法：ou recover <密钥恢复引擎ID> <材料文件> [--private-key <文本|@文件>] [--sample <加密样本文件>] [--plaintext <文本|@文件>] [--set 选项=值]...");

        var engineId = a.Positional[0];
        var engine = EngineCatalog.FindKeyEngine(engineId)
                     ?? throw new UsageException($"未知密钥恢复引擎：{engineId}。可用引擎：{string.Join(", ", EngineCatalog.KeyEngines.Select(e => e.Id))}");

        var materialPath = a.Positional[1];
        if (!File.Exists(materialPath)) throw new UsageException($"材料文件不存在：{materialPath}");
        var material = File.ReadAllBytes(materialPath);

        var options = BuildOptions(engine.Options, a.Sets, engineId);
        var request = new EngineRequest
        {
            PrivateKeyText = ReadTextOrFile(a.Get("private-key")),
            KnownPlaintext = ReadBytesOrText(a.Get("plaintext")),
            CipherSample = ReadCipherSample(a.Get("sample"), options.TryGetValue("cipherLayout", out var layout) ? layout : "raw"),
            Options = options,
        };

        var result = engine.Recover(material, request);
        if (a.Has("json"))
        {
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                success = result.Success, message = result.Message, confidence = result.Confidence,
                keyHex = result.KeyOut != null ? Hex.ToHex(result.KeyOut) : null,
                keyBytes = result.KeyOut?.Length ?? 0, artifactText = result.ArtifactText,
            }, JsonOptions));
        }
        else
        {
            Console.WriteLine(result.Message);
            if (result.KeyOut is { Length: > 0 }) Console.WriteLine($"密钥（hex，{result.KeyOut.Length} 字节）：{Hex.ToHex(result.KeyOut)}");
            if (!string.IsNullOrEmpty(result.ArtifactText)) Console.WriteLine(result.ArtifactText);
        }
        return result.Success ? 0 : 1;
    }

    // ───────────────────────────── 辅助 ─────────────────────────────

    private static Dictionary<string, string> BuildOptions(IReadOnlyList<EngineOption> definitions, List<string> sets, string engineId)
    {
        var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var o in definitions) options[o.Key] = o.DefaultValue;
        var known = definitions.Select(o => o.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in sets)
        {
            var eq = kv.IndexOf('=');
            if (eq <= 0) throw new UsageException($"--set 需要 key=value 形式，收到：{kv}");
            var key = kv[..eq].Trim();
            var value = kv[(eq + 1)..];
            if (definitions.Count > 0 && !known.Contains(key))
                Console.Error.WriteLine($"提示：引擎 {engineId} 没有名为 {key} 的选项（可用 --set 选项见 `ou engines`），仍会原样传入。");
            options[key] = value;
        }
        return options;
    }

    private static IEnumerable<string> ExpandFiles(IEnumerable<string> paths)
    {
        foreach (var p in paths)
        {
            if (Directory.Exists(p))
            {
                foreach (var f in Directory.EnumerateFiles(p, "*", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.OrdinalIgnoreCase)) yield return f;
            }
            else if (File.Exists(p)) yield return p;
            else throw new UsageException($"文件不存在：{p}");
        }
    }

    private static string? ReadTextOrFile(string? value)
    {
        if (string.IsNullOrEmpty(value)) return null;
        if (value.StartsWith('@'))
        {
            var path = value[1..];
            if (!File.Exists(path)) throw new UsageException($"文件不存在：{path}");
            return File.ReadAllText(path);
        }
        return value;
    }

    private static byte[]? ReadBytesOrText(string? value)
    {
        if (string.IsNullOrEmpty(value)) return null;
        if (value.StartsWith('@'))
        {
            var path = value[1..];
            if (!File.Exists(path)) throw new UsageException($"文件不存在：{path}");
            return File.ReadAllBytes(path);
        }
        return Encoding.UTF8.GetBytes(value);
    }

    private static byte[]? ReadHead(string? path, int maxBytes)
    {
        if (string.IsNullOrEmpty(path)) return null;
        if (!File.Exists(path)) throw new UsageException($"文件不存在：{path}");
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var len = (int)Math.Min(maxBytes, fs.Length);
        if (len <= 0) return null;
        var buffer = new byte[len];
        var read = fs.ReadAtLeast(buffer, len, throwOnEndOfStream: false);
        return read == len ? buffer : buffer[..read];
    }

    /// <summary>读取加密文件样本。iv-suffix 布局的 IV 位于文件末尾，必须读完整文件，不能只取前 512 字节。</summary>
    private static byte[]? ReadCipherSample(string? path, string layout)
    {
        if (string.IsNullOrEmpty(path)) return null;
        if (!File.Exists(path)) throw new UsageException($"文件不存在：{path}");
        if (!layout.Equals("iv-suffix", StringComparison.OrdinalIgnoreCase)) return ReadHead(path, 512);

        var info = new FileInfo(path);
        if (info.Length > 128L * 1024 * 1024) throw new UsageException("iv-suffix 布局需要读取完整样本文件，样本不应超过 128 MB");
        var bytes = File.ReadAllBytes(path);
        return bytes.Length == 0 ? null : bytes;
    }

    private static string FormatSize(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:0.0} KB";
        if (bytes < 1024L * 1024 * 1024) return $"{bytes / 1024.0 / 1024.0:0.0} MB";
        return $"{bytes / 1024.0 / 1024.0 / 1024.0:0.00} GB";
    }

    private static void PrintHelp()
    {
        Console.WriteLine("""
OpenUnlocker CLI — 开源勒索文件识别与解密工具（AGPL-3.0-only）

用法：ou <命令> [选项]

命令：
  scan <路径>                      扫描目录或文件，识别勒索家族并给出处置建议
      --out <报告文件.md|.json>     同时导出 Markdown / JSON 报告
      --json                        把扫描报告以 JSON 输出到标准输出
      --no-recursive                不递归子目录
  decrypt <引擎ID> [--key 值] ...  用指定引擎批量解密文件（默认输出到 ./OpenUnlocker_Restored，绝不覆盖原件）
      --key <密钥>                  密钥文本（默认按 hex 解析）
      --key-format hex|base64|utf8  密钥格式（默认 hex 或引擎的 keyFormat 选项）
      --plaintext <文本|@文件>      已知明文样本（keystream-recovery 用）
      --cipher <文本|@文件>         与已知明文对应的密文样本（keystream-recovery 用）
      --set 选项=值                 可重复，设置引擎参数（见 `ou engines`）
      --out <目录>                  输出目录
      --base-dir <目录>             计算相对路径的基准目录
      --keep-ext                    保留原勒索扩展名（默认剥离特征库已知扩展名）
      --delete                      解密成功后删除加密原件（默认保留，谨慎使用）
      --jobs <N>                    并行处理文件数（默认 CPU 核数）
      --json                        以 JSON 输出解密汇总
  recover <引擎ID> <材料文件>      运行密钥恢复引擎（内存转储搜索 / RSA 解包 / PEM 提取）
      --private-key <文本|@文件>    PEM / DER 私钥
      --sample <文件>               加密文件样本（key-search 用）
      --plaintext <文本|@文件>      已知明文样本（key-search 用）
      --set 选项=值                 设置引擎参数
  engines [--json]                 列出全部内置引擎及可配置参数
  families [--status free|partial|key|none] [--search 关键词] [--json]
                                   查询勒索软件特征库
  methods [--json]                 列出加密方法与对应解密思路
  guide [家族ID]                   查看通用应急步骤或指定家族的解密指南
  version                          显示版本

示例：
  ou scan D:\Encrypted --out report.md
  ou decrypt shortkey-bruteforce --set maxKeyLength=3 --out D:\Restored D:\Encrypted\*.xorist
  ou decrypt aes-key --key 00112233445566778899aabbccddeeff --set mode=CBC --set ivSource=zeros --set padding=none D:\Encrypted
  ou decrypt stream-cipher-key --key <32字节hex> --set algorithm=salsa20 --set nonceHex=0102030405060708 D:\Encrypted
  ou decrypt keystream-recovery --plaintext @original.pdf --cipher @original.pdf.locky --out D:\Restored D:\Encrypted
  ou recover key-search dump.bin --sample sample.enc --plaintext "%PDF-1.7" --set algorithms=aes,rc4
  ou recover rsa-unwrap victim.key --private-key @private.pem
""");
    }
}

internal sealed class UsageException : Exception
{
    public UsageException(string message) : base(message) { }
}

/// <summary>极简参数解析：位置参数、--flag、--key value 或 --key=value、可重复的 --set。</summary>
internal sealed class CliArgs
{
    public List<string> Positional { get; } = new();
    public Dictionary<string, string> Options { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<string> Sets { get; } = new();
    public HashSet<string> Flags { get; } = new(StringComparer.OrdinalIgnoreCase);

    public static CliArgs Parse(string[] args, ISet<string> flags)
    {
        var r = new CliArgs();
        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (arg == "--")
            {
                for (i++; i < args.Length; i++) r.Positional.Add(args[i]);
                break;
            }
            if (arg.StartsWith("--", StringComparison.Ordinal))
            {
                var body = arg[2..];
                string key;
                string? val = null;
                var eq = body.IndexOf('=');
                if (eq >= 0) { key = body[..eq]; val = body[(eq + 1)..]; }
                else key = body;
                if (flags.Contains(key) && val == null) { r.Flags.Add(key); continue; }
                if (val == null)
                {
                    if (i + 1 >= args.Length) throw new UsageException($"选项 --{key} 缺少参数值");
                    val = args[++i];
                }
                if (key.Equals("set", StringComparison.OrdinalIgnoreCase)) r.Sets.Add(val);
                else r.Options[key] = val;
            }
            else
            {
                r.Positional.Add(arg);
            }
        }
        return r;
    }

    public string? Get(string key) => Options.TryGetValue(key, out var v) ? v : null;
    public bool Has(string key) => Flags.Contains(key);
}