// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using System.Security.Cryptography;
using System.Text;
using OpenUnlocker.Core.Database;
using OpenUnlocker.Core.Detection;
using OpenUnlocker.Core.Engines;
using OpenUnlocker.Core.Models;
using OpenUnlocker.Core.Scanning;
using OpenUnlocker.Core.Services;
using OpenUnlocker.Core.Util;
using Xunit;

namespace OpenUnlocker.Core.Tests;

public class DatabaseTests
{
    [Fact]
    public void EmbeddedDatabase_LoadsAndIsSubstantial()
    {
        var db = RansomwareDatabase.LoadDefault();
        Assert.True(db.Families.Count >= 80, $"families={db.Families.Count}");
        Assert.True(db.ExtensionCount >= 150, $"extensions={db.ExtensionCount}");
        Assert.True(db.Methods.Count >= 8);
        Assert.NotEmpty(db.Updated);
        Assert.All(db.Families, f => Assert.False(string.IsNullOrWhiteSpace(f.Algorithm)));
    }

    [Theory]
    [InlineData(".WNCRY", "wannacry")]
    [InlineData("wncryt", "wannacry")]
    [InlineData(".locky", "locky")]
    [InlineData(".djvu", "stop-djvu")]
    [InlineData(".gdcb", "gandcrab")]
    [InlineData(".xxx", "teslacrypt")]
    [InlineData(".hive", "hive")]
    [InlineData(".donex", "donex")]
    [InlineData(".darkrace", "donex")]
    [InlineData(".wannaren", "wannaren")]
    [InlineData(".lorenz", "lorenz")]
    [InlineData(".snowsoul", "snowsoul")]
    [InlineData(".qinglong", "snowsoul")]
    [InlineData(".onyx", "onyx")]
    [InlineData(".solidbit", "solidbit")]
    public void ExtensionLookup_IsCaseInsensitive(string ext, string expectedFamilyId)
    {
        var db = RansomwareDatabase.LoadDefault();
        var family = db.FindByExtension(ext);
        Assert.NotNull(family);
        Assert.Equal(expectedFamilyId, family!.Id);
    }

    [Fact]
    public void NoteDetection_UsesMarkersForGenericNames()
    {
        var db = RansomwareDatabase.LoadDefault();
        // 普通 readme.txt 不应被误判
        Assert.Empty(db.MatchNote("readme.txt", "This project is a sample readme."));
        // 有家族特征标记时应命中
        var hit = RansomwareDatabase.LoadDefault().MatchNote("_readme.txt", "restore-my-files.txt ... you have to pay ...");
        Assert.NotEmpty(hit);
        Assert.Equal("stop-djvu", hit[0].Family.Id);
    }

    [Theory]
    [InlineData("HELP_ME_RECOVER_MY_FILES.txt", "hakbit")]
    [InlineData("想解密请看此文本.txt", "wannaren")]
    [InlineData("How to Restore Your Files.html", "esxiargs")]
    public void NoteDetection_CoversMaterialsFamilies(string fileName, string expectedFamilyId)
    {
        var db = RansomwareDatabase.LoadDefault();
        var matches = db.MatchNote(fileName, null);
        Assert.NotEmpty(matches);
        Assert.Equal(expectedFamilyId, matches[0].Family.Id);
    }

    [Fact]
    public void Methods_IncludeAttackSurfaceClassifications()
    {
        var db = RansomwareDatabase.LoadDefault();
        Assert.True(db.Methods.Count >= 16, $"methods={db.Methods.Count}");
        foreach (var id in new[] { "key-disclosure", "prng-time-seed", "partial-encryption", "runtime-key-escrow", "memory-forensics", "no-key-recovery" })
            Assert.Contains(db.Methods, m => m.Id == id);
    }

    [Fact]
    public void NoteDetection_MatchesDistinctiveNames()
    {
        var db = RansomwareDatabase.LoadDefault();
        var matches = db.MatchNote("RyukReadMe.txt", null);
        Assert.NotEmpty(matches);
        Assert.Equal("ryuk", matches[0].Family.Id);
    }

    [Fact]
    public void WildcardMatching_Works()
    {
        Assert.True(RansomwareDatabase.WildcardMatch("abc-readme.txt", "*-readme.txt"));
        Assert.False(RansomwareDatabase.WildcardMatch("readme.txt.bak", "*-readme.txt"));
        Assert.True(RansomwareDatabase.WildcardMatch("clopreadme.txt", "clopreadme.txt"));
    }

    [Fact]
    public void Identifier_FlagsHighEntropyEncryptedFile()
    {
        var db = RansomwareDatabase.LoadDefault();
        var random = new byte[64];
        RandomNumberGenerator.Fill(random);
        var id = RansomwareIdentifier.IdentifyFile(db, "photo.jpg.locky", random);
        Assert.True(id.Identified);
        Assert.Equal("locky", id.Family!.Id);
        Assert.Contains("加密特征", id.Reason);
    }
}

public class ScannerAndServiceTests : IDisposable
{
    private readonly string _root;

    public ScannerAndServiceTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "openunlocker-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, true); } catch { /* ignore */ }
    }

    private static string WriteFile(string path, byte[] content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, content);
        return path;
    }

    [Fact]
    public void Scanner_FindsEncryptedFilesAndNotes()
    {
        var db = RansomwareDatabase.LoadDefault();
        var rnd = new byte[256];
        RandomNumberGenerator.Fill(rnd);
        WriteFile(Path.Combine(_root, "docs", "a.pdf.locky"), rnd);
        WriteFile(Path.Combine(_root, "docs", "b.pdf.locky"), rnd);
        WriteFile(Path.Combine(_root, "pics", "c.jpg.wncry"), rnd);
        WriteFile(Path.Combine(_root, "docs", "_Locky_recover_instructions.txt"),
            Encoding.UTF8.GetBytes("locky recover_instructions: send bitcoin ..."));
        WriteFile(Path.Combine(_root, "normal", "readme.txt"), Encoding.UTF8.GetBytes("just a normal readme"));
        WriteFile(Path.Combine(_root, "normal", "hello.docx"), new byte[] { 0x50, 0x4B, 0x03, 0x04, 1, 2, 3 });

        var scanner = new FileScanner(db);
        var report = scanner.Scan(_root);

        Assert.Equal(3, report.EncryptedFileCount);
        Assert.Equal(1, report.NoteCount);
        Assert.Equal(2, report.Families.Count);
        var locky = report.Families.Single(f => f.FamilyId == "locky");
        Assert.Equal(2, locky.FileCount);
        Assert.Equal("Locky", report.DominantFamilyName);
        Assert.Contains(report.Findings, f => f.Kind == "note" && f.FamilyId == "locky");
        Assert.DoesNotContain(report.Findings, f => f.FileName == "readme.txt");
    }

    [Fact]
    public void Scanner_IsReadOnly()
    {
        var db = RansomwareDatabase.LoadDefault();
        var rnd = new byte[512];
        RandomNumberGenerator.Fill(rnd);
        var path = WriteFile(Path.Combine(_root, "x.txt.xorist"), rnd);
        var before = File.ReadAllBytes(path);
        new FileScanner(db).Scan(_root);
        Assert.Equal(before, File.ReadAllBytes(path));
    }

    [Fact]
    public void DecryptService_RestoresFile_StripsExtension_KeepsOriginal()
    {
        var db = RansomwareDatabase.LoadDefault();
        var plain = Encoding.UTF8.GetBytes("%PDF-1.7\n" + string.Concat(Enumerable.Repeat("Hello OpenUnlocker. ", 30)));
        var key = new byte[] { 0x42 };
        var encrypted = CryptoPrimitives.ApplyKeystream(plain, key, "xor", true);

        var input = WriteFile(Path.Combine(_root, "in", "report.pdf.locky"), encrypted);
        var outDir = Path.Combine(_root, "out");
        var items = new List<DecryptProgress>();
        var service = new DecryptService(db);
        var summary = service.Run(new DecryptJob
        {
            Files = new[] { input },
            BaseDirectory = Path.Combine(_root, "in"),
            Engine = EngineCatalog.FindFileEngine("xor-bruteforce"),
            OutputDirectory = outDir,
            OnProgress = items.Add,
        });

        Assert.Equal(1, summary.Succeeded);
        Assert.Equal(0, summary.Failed);
        var output = Path.Combine(outDir, "report.pdf");
        Assert.True(File.Exists(output));
        Assert.Equal(plain, File.ReadAllBytes(output));
        Assert.True(File.Exists(input), "加密原件必须保留");
        Assert.Single(items);
        Assert.Equal(output, items[0].OutputPath);
    }

    [Fact]
    public void DecryptService_NeverOverwritesExistingOutput()
    {
        var db = RansomwareDatabase.LoadDefault();
        var plain = Encoding.UTF8.GetBytes("%PDF-1.7\n" + new string('K', 200));
        var key = new byte[] { 0x7E };
        var encrypted = CryptoPrimitives.ApplyKeystream(plain, key, "xor", true);
        var input = WriteFile(Path.Combine(_root, "in", "doc.pdf.locky"), encrypted);
        var outDir = Path.Combine(_root, "out");
        Directory.CreateDirectory(outDir);
        File.WriteAllBytes(Path.Combine(outDir, "doc.pdf"), new byte[] { 1, 2, 3 });      // 已存在的输出
        File.WriteAllBytes(Path.Combine(outDir, "doc.restored.pdf"), new byte[] { 4, 5 }); // 已存在的 .restored

        var service = new DecryptService(db);
        var summary = service.Run(new DecryptJob
        {
            Files = new[] { input },
            BaseDirectory = Path.Combine(_root, "in"),
            Engine = EngineCatalog.FindFileEngine("xor-bruteforce"),
            OutputDirectory = outDir,
        });

        Assert.Equal(1, summary.Succeeded);
        var produced = summary.Items[0].OutputPath!;
        Assert.Equal(Path.Combine(outDir, "doc.restored2.pdf"), produced);
        Assert.Equal(plain, File.ReadAllBytes(produced));
        Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes(Path.Combine(outDir, "doc.pdf")));
    }

    [Fact]
    public void DecryptService_ReportsFailureForUnencryptedInput()
    {
        var random = new byte[2048];
        RandomNumberGenerator.Fill(random);
        var input = WriteFile(Path.Combine(_root, "noise.bin.xorist"), random);
        var service = new DecryptService();
        var summary = service.Run(new DecryptJob
        {
            Files = new[] { input },
            Engine = EngineCatalog.FindFileEngine("xor-bruteforce"),
            EngineRequest = new EngineRequest { Options = new Dictionary<string, string> { ["minScore"] = "0.99" } },
            OutputDirectory = Path.Combine(_root, "out"),
        });
        Assert.Equal(0, summary.Succeeded);
        Assert.Equal(1, summary.Failed);
        Assert.False(File.Exists(Path.Combine(_root, "out", "noise.bin")));
    }

    [Fact]
    public void AesService_FullFlow_KeySearchThenDecrypt()
    {
        // 模拟：内存转储里有 32 字节密钥；文件被 AES-256-CBC（IV 前置于密文）加密
        var key = RandomNumberGenerator.GetBytes(32);
        var plain = Encoding.UTF8.GetBytes("%PDF-1.7\n" + string.Concat(Enumerable.Repeat("Confidential report line. ", 40)));
        var pad = 16 - plain.Length % 16;
        var padded = plain.Concat(Enumerable.Repeat((byte)pad, pad)).ToArray();
        var iv = RandomNumberGenerator.GetBytes(16);
        using var aes = Aes.Create();
        aes.Key = key;
        var cipher = aes.EncryptCbc(padded, iv, PaddingMode.None);
        var encrypted = iv.Concat(cipher).ToArray();

        var dump = new byte[64 * 1024];
        RandomNumberGenerator.Fill(dump);
        key.CopyTo(dump, 0x400);

        var search = new KeySearchEngine().Recover(dump, new EngineRequest
        {
            CipherSample = encrypted.Take(64).ToArray(),
            KnownPlaintext = plain.Take(32).ToArray(),
            Options = new Dictionary<string, string> { ["step"] = "16", ["maxScanMb"] = "1", ["cipherLayout"] = "iv-prefix" }
        });
        Assert.True(search.Success, search.Message);
        Assert.Equal(key, search.KeyOut);

        var input = WriteFile(Path.Combine(_root, "a.bin"), encrypted);
        var summary = new DecryptService().Run(new DecryptJob
        {
            Files = new[] { input },
            Engine = EngineCatalog.FindFileEngine("aes-key"),
            EngineRequest = new EngineRequest
            {
                Key = search.KeyOut,
                Options = new Dictionary<string, string>
                {
                    ["mode"] = "CBC", ["keyBits"] = "256", ["ivSource"] = "prefix", ["padding"] = "pkcs7"
                }
            },
            OutputDirectory = Path.Combine(_root, "restored"),
        });
        Assert.Equal(1, summary.Succeeded);
        Assert.Equal(plain, File.ReadAllBytes(summary.Items[0].OutputPath!));
    }

    [Fact]
    public void SignatureInspector_RecognisesCommonFormats()
    {
        Assert.True(FileSignatureInspector.Score(Encoding.ASCII.GetBytes("%PDF-1.7\n...")) > 0.9);
        Assert.Equal("PDF", FileSignatureInspector.Identify(Encoding.ASCII.GetBytes("%PDF-1.4 xxx")));
        Assert.Equal("PNG", FileSignatureInspector.Identify(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0 }));
        var random = new byte[256];
        RandomNumberGenerator.Fill(random);
        Assert.True(FileSignatureInspector.Score(random) < 0.5, FileSignatureInspector.Score(random).ToString());
    }

    [Fact]
    public void RecoveryGuide_DescribesEveryFamilyWithoutThrowing()
    {
        var db = RansomwareDatabase.LoadDefault();
        foreach (var f in db.Families)
        {
            var text = RecoveryGuide.DescribeFamily(f);
            Assert.Contains(f.Name, text);
        }
        Assert.True(RecoveryGuide.GeneralSteps.Count >= 6);
    }
}
public class ParallelDecryptV103Tests : IDisposable
{
    private readonly string _root;

    public ParallelDecryptV103Tests()
    {
        _root = Path.Combine(Path.GetTempPath(), "openunlocker-v103-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, true); } catch { /* 忽略清理失败 */ }
    }

    [Fact]
    public void ParallelDecrypt_RestoresAllFiles_KeepsOrder_AndAvoidsNameCollisions()
    {
        const byte key = 0x5A;
        var dirA = Path.Combine(_root, "a");
        var dirB = Path.Combine(_root, "b");
        Directory.CreateDirectory(dirA);
        Directory.CreateDirectory(dirB);
        var plainA = Encoding.ASCII.GetBytes("%PDF-1.7\nDocument A body " + new string('a', 40));
        var plainB = Encoding.ASCII.GetBytes("%PDF-1.7\nDocument B body " + new string('b', 40));

        var files = new List<string>();
        var pathA = Path.Combine(dirA, "same.pdf");
        var pathB = Path.Combine(dirB, "same.pdf");
        File.WriteAllBytes(pathA, plainA.Select(b => (byte)(b ^ key)).ToArray());
        File.WriteAllBytes(pathB, plainB.Select(b => (byte)(b ^ key)).ToArray());
        files.Add(pathA);
        files.Add(pathB);
        var plains = new List<byte[]> { plainA, plainB };
        for (var i = 0; i < 4; i++)
        {
            var plain = Encoding.ASCII.GetBytes($"%PDF-1.7\nParallel document #{i} " + new string((char)('p' + i), 40));
            var p = Path.Combine(dirA, $"doc{i}.pdf");
            File.WriteAllBytes(p, plain.Select(b => (byte)(b ^ key)).ToArray());
            files.Add(p);
            plains.Add(plain);
        }

        var outDir = Path.Combine(_root, "out");
        var progressCount = 0;
        var summary = new DecryptService(RansomwareDatabase.LoadDefault()).Run(new DecryptJob
        {
            Files = files,
            Engine = EngineCatalog.FindFileEngine("xor-bruteforce"),
            EngineRequest = new EngineRequest
            {
                Options = new Dictionary<string, string> { ["mode"] = "xor", ["maxKeyLength"] = "1", ["minScore"] = "0.9" }
            },
            OutputDirectory = outDir,
            MaxDegreeOfParallelism = 4,
            OnProgress = _ => Interlocked.Increment(ref progressCount),
        });

        Assert.Equal(6, summary.Total);
        Assert.Equal(6, summary.Succeeded);
        Assert.Equal(0, summary.Failed);
        Assert.Equal(6, progressCount);
        Assert.Equal(Enumerable.Range(0, 6), summary.Items.Select(i => i.Index)); // 汇总仍按输入顺序
        Assert.Equal(6, summary.Items.Select(i => i.OutputPath).Distinct().Count());
        for (var i = 0; i < 6; i++)
        {
            Assert.NotNull(summary.Items[i].OutputPath);
            Assert.Equal(plains[i], File.ReadAllBytes(summary.Items[i].OutputPath!));
        }
        Assert.True(File.Exists(Path.Combine(outDir, "same.pdf")));
        Assert.True(File.Exists(Path.Combine(outDir, "same.restored.pdf")));
    }

    [Fact]
    public void DecryptService_CanBeCancelled_BeforeWorkStarts()
    {
        var file = Path.Combine(_root, "x.pdf");
        File.WriteAllBytes(file, Encoding.ASCII.GetBytes("%PDF-1.7\n" + new string('x', 40)).Select(b => (byte)(b ^ 0x11)).ToArray());
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        Assert.Throws<OperationCanceledException>(() => new DecryptService().Run(new DecryptJob
        {
            Files = new[] { file },
            Engine = EngineCatalog.FindFileEngine("xor-bruteforce"),
            OutputDirectory = Path.Combine(_root, "out"),
            CancellationToken = cts.Token,
        }));
    }
}
