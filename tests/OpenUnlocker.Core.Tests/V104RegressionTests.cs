// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using System.Security.Cryptography;
using System.Text;
using OpenUnlocker.Core.Database;
using OpenUnlocker.Core.Engines;
using OpenUnlocker.Core.Models;
using OpenUnlocker.Core.Scanning;
using OpenUnlocker.Core.Services;
using OpenUnlocker.Core.Util;
using Xunit;

namespace OpenUnlocker.Core.Tests;

/// <summary>v1.0.4 全项目审计发现的缺陷的回归测试。</summary>
public class V104RegressionTests : IDisposable
{
    private readonly List<string> _tempDirs = new();

    private string NewTempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "ou104_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        _tempDirs.Add(dir);
        return dir;
    }

    public void Dispose()
    {
        foreach (var d in _tempDirs)
        {
            try { Directory.Delete(d, recursive: true); } catch { /* 忽略清理失败 */ }
        }
    }

    private static EngineRequest Req(byte[]? key, params (string Key, string Value)[] options)
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (k, v) in options) dict[k] = v;
        return new EngineRequest { Key = key, Options = dict };
    }

    // ───────────────────────── 参数校验 ─────────────────────────

    [Fact]
    public void ShortKeyBruteForce_InvalidMinScore_Fails()
    {
        var engine = new XorBruteForceEngine();
        var data = Encoding.ASCII.GetBytes("just some text without any encryption at all, 1234567890");

        var r1 = engine.Decrypt(data, Req(null, ("minScore", "abc")));
        Assert.False(r1.Success);
        Assert.Contains("minScore", r1.Message);

        var r2 = engine.Decrypt(data, Req(null, ("minScore", "1.5")));
        Assert.False(r2.Success);
        Assert.Contains("minScore", r2.Message);

        var r3 = engine.Decrypt(data, Req(null, ("minScore", "-0.1")));
        Assert.False(r3.Success);
    }

    [Fact]
    public void ShortKeyBruteForce_FailureMessage_ReportsRequestedMode()
    {
        var engine = new XorBruteForceEngine();
        // 随机字节：任何 1 字节变换都无法得到可识别文件头/文本
        var rnd = new byte[128];
        new Random(42).NextBytes(rnd);
        for (var i = 0; i < rnd.Length; i++) if (rnd[i] < 0x80) rnd[i] |= 0x80;

        var add = engine.Decrypt(rnd, Req(null, ("mode", "add"), ("maxKeyLength", "1")));
        Assert.False(add.Success);
        Assert.Contains("add", add.Message);

        var sub = engine.Decrypt(rnd, Req(null, ("mode", "sub"), ("maxKeyLength", "1")));
        Assert.False(sub.Success);
        Assert.Contains("sub", sub.Message);
    }

    [Fact]
    public void XorKeyed_InvalidMode_FailsGracefully()
    {
        var engine = new XorKeyedEngine();
        var res = engine.Decrypt(Encoding.ASCII.GetBytes("hello world"), Req(new byte[] { 1, 2, 3 }, ("mode", "rot13")));
        Assert.False(res.Success);
        Assert.Contains("变换模式", res.Message);
    }

    [Fact]
    public void Aes_InvalidPaddingOrIvSource_Fails()
    {
        var engine = new AesKeyEngine();
        var key = new byte[16];
        var data = new byte[32];
        var badPadding = engine.Decrypt(data, Req(key, ("mode", "CBC"), ("keyBits", "128"), ("padding", "iso7816")));
        Assert.False(badPadding.Success);
        Assert.Contains("填充", badPadding.Message);

        var badIv = engine.Decrypt(data, Req(key, ("mode", "CBC"), ("keyBits", "128"), ("ivSource", "random")));
        Assert.False(badIv.Success);
        Assert.Contains("IV", badIv.Message);
    }

    [Fact]
    public void Xtea_InvalidEndianOrPadding_Fails()
    {
        var engine = new XteaEngine();
        var key = new byte[16];
        var data = new byte[16];
        var badEndian = engine.Decrypt(data, Req(key, ("algorithm", "xtea"), ("endian", "middle")));
        Assert.False(badEndian.Success);
        Assert.Contains("字节序", badEndian.Message);

        var badPadding = engine.Decrypt(data, Req(key, ("algorithm", "xtea"), ("padding", "whitespace")));
        Assert.False(badPadding.Success);
        Assert.Contains("填充", badPadding.Message);
    }

    [Fact]
    public void StreamCipher_TwelveByteNonceCounterMustFit32Bits()
    {
        var key = Enumerable.Range(0, 32).Select(i => (byte)i).ToArray();
        var nonce12 = Convert.ToHexString(Enumerable.Range(0, 12).Select(i => (byte)(i + 1)).ToArray());
        var engine = new StreamCipherEngine();

        var tooBig = engine.Decrypt(new byte[64], new EngineRequest
        {
            Key = key,
            Options = new Dictionary<string, string> { ["algorithm"] = "chacha20", ["nonceHex"] = nonce12, ["counter"] = "4294967296" }
        });
        Assert.False(tooBig.Success);
        Assert.Contains("32 位", tooBig.Message);

        // 8 字节 nonce 的 DJB 变体使用 64 位计数器，超过 2^32 必须能正常工作
        var nonce8 = Convert.FromHexString("0102030405060708");
        var plain = Encoding.ASCII.GetBytes("%PDF-1.7\nOpenUnlocker v1.0.4 counter test");
        var cipher = StreamCipherEngine.ChaCha20Xor(plain, key, nonce8, 4294967296UL);
        var res = engine.Decrypt(cipher, new EngineRequest
        {
            Key = key,
            Options = new Dictionary<string, string>
            {
                ["algorithm"] = "chacha20", ["nonceHex"] = "0102030405060708", ["counter"] = "4294967296"
            }
        });
        Assert.True(res.Success, res.Message);
        Assert.Equal(plain, res.Data);
    }

    // ───────────────────────── 密钥搜索边界 ─────────────────────────

    [Fact]
    public void KeySearch_HandlesHintLongerThanCipherSample_AesCbcIvPrefix()
    {
        var key = Convert.FromHexString("00112233445566778899AABBCCDDEEFF");
        var iv = Enumerable.Range(1, 16).Select(i => (byte)i).ToArray();
        var plain = new byte[32];
        Encoding.ASCII.GetBytes("%PDF-1.7\nOpenUnlocker test").CopyTo(plain, 0);

        using var aes = Aes.Create();
        aes.Key = key;
        var enc = aes.EncryptCbc(plain, iv, PaddingMode.None);
        var cipher = new byte[48];
        iv.CopyTo(cipher, 0);
        enc.CopyTo(cipher, 16);

        var dump = new byte[128];
        key.CopyTo(dump, 16); // 步长 16，密钥落在偏移 0x10

        // 提示 64 字节，但样本主体只有 32 字节；数组后半段填非零以暴露越界/错比
        var hint = Enumerable.Repeat((byte)'X', 64).ToArray();
        plain.CopyTo(hint, 0);

        var res = new KeySearchEngine().Recover(dump, new EngineRequest
        {
            CipherSample = cipher,
            KnownPlaintext = hint,
            Options = new Dictionary<string, string>
            {
                ["cipherLayout"] = "iv-prefix", ["keySizes"] = "16", ["step"] = "16", ["algorithms"] = "aes"
            }
        });
        Assert.True(res.Success, res.Message);
        Assert.Equal(key, res.KeyOut);
    }

    [Fact]
    public void KeySearch_HandlesHintLongerThanCipherSample_Rc4()
    {
        var key = Convert.FromHexString("0102030405060708090A0B0C0D0E0F10");
        var plain = new byte[48];
        Encoding.ASCII.GetBytes("%PDF-1.7\nOpenUnlocker rc4 test payload").CopyTo(plain, 0);
        var cipher = Rc4KeyEngine.Rc4Crypt(plain, key, 0);

        var dump = new byte[128];
        key.CopyTo(dump, 16);

        var hint = Enumerable.Repeat((byte)'X', 64).ToArray();
        plain.CopyTo(hint, 0);

        var res = new KeySearchEngine().Recover(dump, new EngineRequest
        {
            CipherSample = cipher,
            KnownPlaintext = hint,
            Options = new Dictionary<string, string>
            {
                ["cipherLayout"] = "raw", ["keySizes"] = "16", ["step"] = "16", ["algorithms"] = "rc4"
            }
        });
        Assert.True(res.Success, res.Message);
        Assert.Equal(key, res.KeyOut);
    }

    [Fact]
    public void KeySearch_InvalidAlgorithms_FailsWithClearMessage()
    {
        var res = new KeySearchEngine().Recover(new byte[128], new EngineRequest
        {
            CipherSample = new byte[64],
            Options = new Dictionary<string, string> { ["algorithms"] = "rot13" }
        });
        Assert.False(res.Success);
        Assert.Contains("尝试算法", res.Message);
    }

    // ───────────────────────── 预筛与签名 ─────────────────────────

    [Fact]
    public void PrefixFilter_AllowsAllZeroHead_SoIsoCandidatesAreNotMissed()
    {
        // ISO9660 的 "CD001" 在 0x8001，前 8 字节全零；预筛必须放行，Score 才能命中
        var iso = new byte[0x8006];
        Encoding.ASCII.GetBytes("CD001").CopyTo(iso, 0x8001);
        Assert.True(FileSignatureInspector.Score(iso) >= 0.9);
        Assert.True(FileSignatureInspector.LooksPlausiblePrefix(iso));
        Assert.Equal("ISO", FileSignatureInspector.Identify(iso));

        Assert.True(FileSignatureInspector.LooksPlausiblePrefix(new byte[8]));
    }

    // ───────────────────────── 扫描器 ─────────────────────────

    [Fact]
    public void Scanner_AcceptsSingleFile()
    {
        var dir = NewTempDir();
        var file = Path.Combine(dir, "doc.pdf.wncry");
        var rnd = new byte[512];
        new Random(7).NextBytes(rnd);
        File.WriteAllBytes(file, rnd);

        var db = RansomwareDatabase.LoadDefault();
        var report = new FileScanner(db).Scan(file);
        Assert.Equal(1, report.FilesInspected);
        Assert.Equal(1, report.EncryptedFileCount);
        Assert.Contains(report.Families, f => f.FamilyId == "wannacry");
    }

    [Fact]
    public void Scanner_DetectsGenericNamedNoteByContentMarker()
    {
        var dir = NewTempDir();
        File.WriteAllText(Path.Combine(dir, "README.txt"), "Ooops, your files have been encrypted! Send BTC to ...");
        var rnd = new byte[256];
        new Random(9).NextBytes(rnd);
        File.WriteAllBytes(Path.Combine(dir, "photo.jpg.wncry"), rnd);

        var db = RansomwareDatabase.LoadDefault();
        var report = new FileScanner(db).Scan(dir);
        Assert.Equal(1, report.NoteCount);
        var note = report.Findings.First(f => f.Kind == "note");
        Assert.Equal("wannacry", note.FamilyId);
        Assert.Equal("README.txt", note.FileName);
    }

    // ───────────────────────── 解密服务 ─────────────────────────

    private sealed class SlowEngine : IFileDecryptEngine
    {
        public string Id => "slow-test";
        public string Name => "slow-test";
        public string Category => "Test";
        public string Description => "test";
        public bool NeedsKeyMaterial => false;
        public IReadOnlyList<EngineOption> Options => Array.Empty<EngineOption>();
        public EngineResult Decrypt(byte[] data, EngineRequest request)
        {
            Thread.Sleep(25);
            return EngineResult.Ok(data, "ok", 1.0);
        }
    }

    [Fact]
    public void DecryptService_ProgressCallbackIsSerialized_InParallelMode()
    {
        var inDir = NewTempDir();
        var outDir = NewTempDir();
        var files = new List<string>();
        for (var i = 0; i < 12; i++)
        {
            var p = Path.Combine(inDir, $"f{i}.bin");
            File.WriteAllBytes(p, new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 });
            files.Add(p);
        }

        var active = 0;
        var maxActive = 0;
        var count = 0;
        var service = new DecryptService();
        var summary = service.Run(new DecryptJob
        {
            Files = files,
            BaseDirectory = inDir,
            Engine = new SlowEngine(),
            OutputDirectory = outDir,
            MaxDegreeOfParallelism = 6,
            OnProgress = _ =>
            {
                var cur = Interlocked.Increment(ref active);
                Interlocked.Increment(ref count);
                int seen;
                do { seen = Volatile.Read(ref maxActive); if (cur <= seen) break; }
                while (Interlocked.CompareExchange(ref maxActive, cur, seen) != seen);
                Thread.Sleep(2);
                Interlocked.Decrement(ref active);
            }
        });

        Assert.Equal(12, summary.Succeeded);
        Assert.Equal(12, count);
        Assert.Equal(1, maxActive);
    }

    // ───────────────────────── 特征库一致性 ─────────────────────────

    [Fact]
    public void Database_InternalEngineIdsResolveToRealEngines()
    {
        var db = RansomwareDatabase.LoadDefault();
        foreach (var f in db.Families)
        {
            if (string.IsNullOrEmpty(f.Engine) || f.Engine is "external" or "none") continue;
            var engine = EngineCatalog.FindFileEngine(f.Engine);
            Assert.True(engine != null, $"{f.Id} 引用了不存在的引擎：{f.Engine}");
            Assert.Equal(engine!.Id, f.Engine); // 不允许数据里写旧 ID / 带说明文字的 ID
        }
    }

    [Fact]
    public void Database_ExtensionsAreNormalizedAndUniquePerFamily()
    {
        var db = RansomwareDatabase.LoadDefault();
        foreach (var f in db.Families)
        {
            var lowered = f.Extensions.Select(e => e.ToLowerInvariant()).ToList();
            Assert.Equal(lowered.Count, lowered.Distinct().Count());
            foreach (var e in lowered)
            {
                Assert.StartsWith(".", e);
                Assert.Equal(e.ToLowerInvariant(), e);
            }
        }
    }

    [Fact]
    public void ReportExporter_EscapesBacktickInRootPath()
    {
        var report = new ScanReport { RootPath = "D:\\weird`dir", StartedAt = DateTimeOffset.Now };
        var md = ReportExporter.ToMarkdown(report);
        var line = md.Split('\n').First(l => l.Contains("扫描目录"));
        Assert.Contains("weird'dir", line);
    }
}