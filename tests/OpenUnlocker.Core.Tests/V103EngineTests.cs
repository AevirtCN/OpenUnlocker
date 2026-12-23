// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using OpenUnlocker.Core.Engines;
using OpenUnlocker.Core.Models;
using OpenUnlocker.Core.Services;
using OpenUnlocker.Core.Util;
using Xunit;
using Xunit.Abstractions;

namespace OpenUnlocker.Core.Tests;

public class ShortKeyBruteForceV103Tests
{
    private static readonly byte[] PdfPlain = Encoding.ASCII.GetBytes("%PDF-1.7\n1 0 obj\n<< /Type /Catalog /OpenUnlocker v1.0.3 >>\nendobj\n" + new string('x', 220));

    private readonly ITestOutputHelper _out;
    public ShortKeyBruteForceV103Tests(ITestOutputHelper output) => _out = output;

    // ADD 加密：c = p + k（由 ADD 模式解密）；SUB 加密：c = p - k（由 SUB 模式解密）
    private static byte[] EncryptAdd(byte[] plain, byte[] key)
    {
        var c = new byte[plain.Length];
        for (var i = 0; i < plain.Length; i++) c[i] = (byte)(plain[i] + key[i % key.Length]);
        return c;
    }

    private static byte[] EncryptSub(byte[] plain, byte[] key)
    {
        var c = new byte[plain.Length];
        for (var i = 0; i < plain.Length; i++) c[i] = (byte)(plain[i] - key[i % key.Length]);
        return c;
    }

    [Fact]
    public void ShortKeyBruteForce_DoesNotFalsePositiveOnAesCiphertext()
    {
        // 复现 WannaCry 合成样本暴露的误报：AES-CBC 密文在 2 字节 XOR/ADD/SUB 暴破下
        // 总能撞出 "BM"/"MZ" 前缀，但结构复核后不应再被判为“成功”
        var plain = Encoding.UTF8.GetBytes(new string('A', 16) + string.Concat(Enumerable.Repeat("OpenUnlocker 合成测试数据 2026。", 220)));
        var key = new byte[] { 0x00, 0x11, 0x22, 0x33, 0x44, 0x55, 0x66, 0x77, 0x88, 0x99, 0xAA, 0xBB, 0xCC, 0xDD, 0xEE, 0xFF };
        using var aes = Aes.Create();
        aes.Key = key; aes.IV = new byte[16]; aes.Mode = CipherMode.CBC; aes.Padding = PaddingMode.PKCS7;
        var cipher = aes.CreateEncryptor().TransformFinalBlock(plain, 0, plain.Length);

        var engine = new XorBruteForceEngine();
        foreach (var maxLen in new[] { "1", "2" })
        {
            var result = engine.Decrypt(cipher, new EngineRequest
            {
                Options = new Dictionary<string, string> { ["mode"] = "auto", ["maxKeyLength"] = maxLen, ["minScore"] = "0.6" }
            });
            _out.WriteLine($"maxKeyLength={maxLen}: success={result.Success} msg={result.Message}");
            Assert.False(result.Success, $"AES 密文不应被短密钥暴破判为成功（maxKeyLength={maxLen}）：{result.Message}");
        }
    }

    [Fact]
    public void AutoMode_FindsTwoByteAddKey()
    {
        var key = new byte[] { 0x37, 0xC1 };
        var cipher = EncryptAdd(PdfPlain, key); // 加密：c = p + k
        var engine = new XorBruteForceEngine();
        var result = engine.Decrypt(cipher, new EngineRequest
        {
            Options = new Dictionary<string, string> { ["mode"] = "auto", ["maxKeyLength"] = "2", ["minScore"] = "0.9" }
        });
        Assert.True(result.Success, result.Message);
        Assert.Equal(PdfPlain, result.Data);
        Assert.Contains("37c1", result.Message);
        Assert.Contains("add", result.Message);
    }

    [Fact]
    public void AutoMode_FindsTwoByteSubKey()
    {
        var key = new byte[] { 0x9A, 0x21 };
        var cipher = EncryptSub(PdfPlain, key); // 加密：c = p - k
        var engine = new XorBruteForceEngine();
        var result = engine.Decrypt(cipher, new EngineRequest
        {
            Options = new Dictionary<string, string> { ["maxKeyLength"] = "2", ["minScore"] = "0.9" }
        });
        Assert.True(result.Success, result.Message);
        Assert.Equal(PdfPlain, result.Data);
        // 自动模式下 ADD 与 SUB 等价（密钥取反），不锁定具体密钥字节；固定 sub 模式见 Keyed 测试与下方断言
        Assert.Contains("add", result.Message);
    }

    [Fact]
    public void BruteForce_FindsSingleByteAddKey()
    {
        var key = new byte[] { 0x5C };
        var cipher = EncryptAdd(PdfPlain, key);
        var engine = new XorBruteForceEngine();
        var result = engine.Decrypt(cipher, new EngineRequest
        {
            Options = new Dictionary<string, string> { ["mode"] = "add", ["maxKeyLength"] = "1", ["minScore"] = "0.9" }
        });
        Assert.True(result.Success, result.Message);
        Assert.Equal(PdfPlain, result.Data);
        Assert.Contains("5c", result.Message);
    }

    [Fact]
    public void BruteForce_FindsThreeByteXorKey_WithinReasonableTime()
    {
        var key = new byte[] { 0x12, 0x34, 0x56 };
        var cipher = CryptoPrimitives.ApplyKeystream(PdfPlain, key, "xor", true);
        var engine = new XorBruteForceEngine();
        var sw = Stopwatch.StartNew();
        var result = engine.Decrypt(cipher, new EngineRequest
        {
            Options = new Dictionary<string, string> { ["mode"] = "xor", ["maxKeyLength"] = "3", ["minScore"] = "0.9" }
        });
        sw.Stop();
        _out.WriteLine($"3 字节 XOR 枚举用时 {sw.ElapsedMilliseconds} ms");
        Assert.True(result.Success, result.Message);
        Assert.Equal(PdfPlain, result.Data);
        Assert.Contains("123456", result.Message);
    }

    [Fact]
    public void BruteForce_FindsThreeByteSubKey()
    {
        var key = new byte[] { 0xAA, 0xBB, 0xCC };
        var cipher = EncryptSub(PdfPlain, key); // 加密：c = p - k，解密走 sub（p = c + k）
        var engine = new XorBruteForceEngine();
        var sw = Stopwatch.StartNew();
        var result = engine.Decrypt(cipher, new EngineRequest
        {
            Options = new Dictionary<string, string> { ["mode"] = "sub", ["maxKeyLength"] = "3", ["minScore"] = "0.9" }
        });
        sw.Stop();
        _out.WriteLine($"3 字节 SUB 枚举用时 {sw.ElapsedMilliseconds} ms");
        Assert.True(result.Success, result.Message);
        Assert.Equal(PdfPlain, result.Data);
        Assert.Contains("aabbcc", result.Message);
    }

    [Fact]
    public void TextScoring_IsHighForUtf8ChineseText()
    {
        var text = Encoding.UTF8.GetBytes("会议纪要：今天讨论了备份策略与恢复演练安排，下一步由运维组落实。\n" + new string('A', 160));
        Assert.Equal("纯文本", FileSignatureInspector.Identify(text));
        Assert.True(FileSignatureInspector.Score(text) >= 0.93, FileSignatureInspector.Score(text).ToString());
        var withSpaces = Encoding.ASCII.GetBytes("Quarterly incident response report: recovered 42 files, 0 failures.\n" + new string('a', 160));
        Assert.True(FileSignatureInspector.Score(withSpaces) >= 0.955, FileSignatureInspector.Score(withSpaces).ToString());
    }

    [Fact]
    public void KeystreamRecovery_AutoMode_DetectsAdd()
    {
        // 周期 4 字节的 ADD 密钥流：用文件 1 的 64 字节已知明文对恢复密钥流，再自动识别模式去解文件 2
        var key = new byte[] { 0x10, 0x20, 0x30, 0x40 };
        static byte[] EncryptAdd(byte[] plain, byte[] k)
        {
            var c = new byte[plain.Length];
            for (var i = 0; i < plain.Length; i++) c[i] = (byte)(plain[i] + k[i % k.Length]);
            return c;
        }
        var plain1 = Encoding.ASCII.GetBytes("%PDF-1.6\n" + new string('A', 120));
        var plain2 = Encoding.ASCII.GetBytes("%PDF-1.6\nsecond document with same additive key stream!\n%%EOF\n");
        var cipher1 = EncryptAdd(plain1, key);
        var cipher2 = EncryptAdd(plain2, key);

        var engine = new KeystreamRecoveryEngine();
        var result = engine.Decrypt(cipher2, new EngineRequest
        {
            KnownPlaintext = plain1.Take(64).ToArray(),
            KnownCiphertext = cipher1.Take(64).ToArray(),
            Options = new Dictionary<string, string> { ["mode"] = "auto" }
        });
        Assert.True(result.Success, result.Message);
        Assert.Equal(plain2, result.Data);
        Assert.Contains("add", result.Message);
        Assert.Contains("自动识别", result.Message);
    }

    [Fact]
    public void Catalog_LegacyIdAliasResolvesToNewEngine()
    {
        var engine = EngineCatalog.FindFileEngine("xor-bruteforce");
        Assert.NotNull(engine);
        Assert.Equal("shortkey-bruteforce", engine!.Id);
        Assert.Equal("shortkey-bruteforce", EngineCatalog.FindFileEngine("shortkey-bruteforce")!.Id);
        Assert.NotNull(EngineCatalog.FindFileEngine("stream-cipher-key"));
        Assert.NotNull(EngineCatalog.FindFileEngine("xtea-key"));
        Assert.True(EngineCatalog.FileEngines.Count >= 7);
    }
}

public class StreamCipherTests
{
    // 参考向量由 pycryptodome 3.20.0 独立生成（key = 00 01 02 … 1f）
    private const string KeyHex = "000102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f";
    private const string PlainHex = "255044462d312e370a4f70656e556e6c6f636b65722073747265616d20636970686572207465737420766563746f72207061796c6f616420303132333435363738394142434445460a";

    private static byte[] FromHex(string hex) => Hex.Parse(hex)!;

    [Fact]
    public void ChaCha20_RfcVector_12ByteNonce_Counter0_And_Counter1()
    {
        var key = FromHex(KeyHex);
        var plain = FromHex(PlainHex);
        var nonce = FromHex("000102030405060708090a0b");

        var ct0 = StreamCipherEngine.ChaCha20Xor(plain, key, nonce, 0);
        Assert.Equal("356ab557ecba7aaa336bffd51335acf6fab2b0edaab284c0dd15fb32f419f73bbd9ae845f9b05f04ab997a6c16444567746eda397c61d5d2a32438bb563869dab1c249426a53e006bd", Convert.ToHexString(ct0).ToLowerInvariant());

        var ct1 = StreamCipherEngine.ChaCha20Xor(plain, key, nonce, 1);
        Assert.Equal("acab4c4604268b77bdcc4f96f648600fa613d9822354decd94f24ea855a3cf4c84e55ed3927bc2ec174413bb11fbfd030ee5d0189249dcbb2289eb34a47aa8e14141fd8fa65069afce", Convert.ToHexString(ct1).ToLowerInvariant());
    }

    [Fact]
    public void ChaCha20_8ByteNonce80BitCounter_Vector()
    {
        var key = FromHex(KeyHex);
        var plain = FromHex(PlainHex);
        var nonce = FromHex("0001020304050607");
        var ct = StreamCipherEngine.ChaCha20Xor(plain, key, nonce, 0);
        Assert.Equal("d2c8e5cfdca4c85e885f2f9e0a5ed9191034f6c664228fe79e64cd3bd839aab15cc1265b075e35351034ac277426654975b2c735857d37d16927276f1fdd122d0039cad865f870d214", Convert.ToHexString(ct).ToLowerInvariant());
    }

    [Fact]
    public void XChaCha20_24ByteNonce_Vector()
    {
        var key = FromHex(KeyHex);
        var plain = FromHex(PlainHex);
        var nonce = FromHex("000102030405060708090a0b0c0d0e0f1011121314151617");
        var ct = StreamCipherEngine.ChaCha20Xor(plain, key, nonce, 0);
        Assert.Equal("c06a2588dc60c6230b490d86548aae42ffc84b361394e827edbf1e6343d2d50d009e9c76bda77f4db6783c3c4ac81eb7e865a9e09513ea46fb6e4458b03bf028a6fb4e3dd396c8e839", Convert.ToHexString(ct).ToLowerInvariant());
    }

    [Fact]
    public void Salsa20_8ByteNonce_Vector_And_CounterBlock()
    {
        var key = FromHex(KeyHex);
        var plain = FromHex(PlainHex);
        var nonce = FromHex("0001020304050607");
        var ct = StreamCipherEngine.Salsa20Xor(plain, key, nonce, 0);
        Assert.Equal("0bfd4b19356607f9dc3dc3cc46b13a9b40b82fcd09bcaba66b818d798e9aafcc1fda775f223ca401183e9db08a19ee858db97c1129530db0d5c004d1c8828d4b99036a1b9a403ecbb4", Convert.ToHexString(ct).ToLowerInvariant());

        // 计数器从 1 开始：应等价于跳过前 64 字节密钥流
        var zeros128 = new byte[128];
        var ks = StreamCipherEngine.Salsa20Xor(zeros128, key, nonce, 0);
        var block1 = StreamCipherEngine.Salsa20Xor(new byte[64], key, nonce, 1);
        Assert.Equal(ks[64..128], block1);
    }

    [Fact]
    public void Engine_DecryptsChaCha20_WithHexKeyAndOptions()
    {
        var key = FromHex(KeyHex);
        var plain = FromHex(PlainHex);
        var nonce = FromHex("000102030405060708090a0b");
        var ct = StreamCipherEngine.ChaCha20Xor(plain, key, nonce, 1);

        var engine = new StreamCipherEngine();
        var result = engine.Decrypt(ct, new EngineRequest
        {
            Key = key,
            Options = new Dictionary<string, string>
            {
                ["algorithm"] = "chacha20", ["nonceHex"] = "000102030405060708090a0b", ["counter"] = "1",
            }
        });
        Assert.True(result.Success, result.Message);
        Assert.Equal(plain, result.Data);
        Assert.Contains("PDF", result.Message);
        Assert.True(result.Confidence > 0.9);
    }

    [Fact]
    public void Engine_DecryptsSalsa20_WithPassphraseDerivation()
    {
        var nonce = FromHex("a1b2c3d4e5f60708");
        var key = SHA256.HashData(Encoding.UTF8.GetBytes("open-unlocker-password"));
        var plain = FromHex(PlainHex);
        var ct = StreamCipherEngine.Salsa20Xor(plain, key, nonce, 0);

        var engine = new StreamCipherEngine();
        var result = engine.Decrypt(ct, new EngineRequest
        {
            Passphrase = "open-unlocker-password",
            Options = new Dictionary<string, string>
            {
                ["algorithm"] = "salsa20", ["keyDerivation"] = "sha256", ["nonceHex"] = "a1b2c3d4e5f60708",
            }
        });
        Assert.True(result.Success, result.Message);
        Assert.Equal(plain, result.Data);
    }

    [Fact]
    public void Engine_ValidatesNonceLength()
    {
        var engine = new StreamCipherEngine();
        var result = engine.Decrypt(new byte[64], new EngineRequest
        {
            Key = FromHex(KeyHex),
            Options = new Dictionary<string, string> { ["algorithm"] = "salsa20", ["nonceHex"] = "0011" }
        });
        Assert.False(result.Success);
        Assert.Contains("8 字节", result.Message);
    }
}

public class XteaTests
{
    private const string KeyHex = "000102030405060708090a0b0c0d0e0f";
    private static readonly byte[] Plain = Encoding.ASCII.GetBytes("%PDF-1.7\nOpenUnlocker XTEA test payload — 0123456789 中文测试\n");

    private static byte[] PadPkcs7(byte[] data, int block)
    {
        var pad = block - data.Length % block;
        var output = new byte[data.Length + pad];
        Buffer.BlockCopy(data, 0, output, 0, data.Length);
        for (var i = data.Length; i < output.Length; i++) output[i] = (byte)pad;
        return output;
    }

    private static uint Read(ReadOnlySpan<byte> s, bool big) => big
        ? (uint)((s[0] << 24) | (s[1] << 16) | (s[2] << 8) | s[3])
        : (uint)(s[0] | (s[1] << 8) | (s[2] << 16) | (s[3] << 24));

    private static void Write(Span<byte> s, uint v, bool big)
    {
        if (big) { s[0] = (byte)(v >> 24); s[1] = (byte)(v >> 16); s[2] = (byte)(v >> 8); s[3] = (byte)v; }
        else { s[0] = (byte)v; s[1] = (byte)(v >> 8); s[2] = (byte)(v >> 16); s[3] = (byte)(v >> 24); }
    }

    private static byte[] EncryptXtea(byte[] data, uint[] k, bool tea, int cycles, bool cbc, byte[]? iv, bool bigEndian)
    {
        var padded = PadPkcs7(data, 8);
        var output = new byte[padded.Length];
        uint prev0 = 0, prev1 = 0;
        if (cbc && iv != null) { prev0 = Read(iv.AsSpan(0, 4), bigEndian); prev1 = Read(iv.AsSpan(4, 4), bigEndian); }
        for (var off = 0; off < padded.Length; off += 8)
        {
            var v0 = Read(padded.AsSpan(off, 4), bigEndian);
            var v1 = Read(padded.AsSpan(off + 4, 4), bigEndian);
            if (cbc) { v0 ^= prev0; v1 ^= prev1; }
            if (tea) XteaEngine.TeaEncryptBlock(ref v0, ref v1, k, cycles);
            else XteaEngine.XteaEncryptBlock(ref v0, ref v1, k, cycles);
            if (cbc) { prev0 = v0; prev1 = v1; }
            Write(output.AsSpan(off, 4), v0, bigEndian);
            Write(output.AsSpan(off + 4, 4), v1, bigEndian);
        }
        return output;
    }

    private static uint[] KeyWords(string keyHex, bool bigEndian)
    {
        var key = Hex.Parse(keyHex)!;
        var k = new uint[4];
        for (var i = 0; i < 4; i++) k[i] = Read(key.AsSpan(i * 4, 4), bigEndian);
        return k;
    }

    [Fact]
    public void Xtea_Ecb_Pkcs7_RoundTrip()
    {
        var cipher = EncryptXtea(Plain, KeyWords(KeyHex, false), tea: false, cycles: 32, cbc: false, iv: null, bigEndian: false);
        var engine = new XteaEngine();
        var result = engine.Decrypt(cipher, new EngineRequest { Key = Hex.Parse(KeyHex) });
        Assert.True(result.Success, result.Message);
        Assert.Equal(Plain, result.Data);
        Assert.Contains("PDF", result.Message);
    }

    [Fact]
    public void Xtea_Cbc_BigEndian_64Rounds_RoundTrip()
    {
        var iv = Hex.Parse("0102030405060708")!;
        var cipher = EncryptXtea(Plain, KeyWords(KeyHex, true), tea: false, cycles: 64, cbc: true, iv: iv, bigEndian: true);
        var engine = new XteaEngine();
        var result = engine.Decrypt(cipher, new EngineRequest
        {
            Key = Hex.Parse(KeyHex),
            Options = new Dictionary<string, string>
            {
                ["algorithm"] = "xtea", ["mode"] = "CBC", ["rounds"] = "64", ["endian"] = "big", ["ivHex"] = "0102030405060708",
            }
        });
        Assert.True(result.Success, result.Message);
        Assert.Equal(Plain, result.Data);
    }

    [Fact]
    public void Tea_Ecb_RoundTrip()
    {
        var cipher = EncryptXtea(Plain, KeyWords(KeyHex, false), tea: true, cycles: 32, cbc: false, iv: null, bigEndian: false);
        var engine = new XteaEngine();
        var result = engine.Decrypt(cipher, new EngineRequest
        {
            Key = Hex.Parse(KeyHex),
            Options = new Dictionary<string, string> { ["algorithm"] = "tea" }
        });
        Assert.True(result.Success, result.Message);
        Assert.Equal(Plain, result.Data);
    }

    [Fact]
    public void Xtea_WrongKey_FailsPaddingCheck()
    {
        var cipher = EncryptXtea(Plain, KeyWords(KeyHex, false), tea: false, cycles: 32, cbc: false, iv: null, bigEndian: false);
        var engine = new XteaEngine();
        // 1/256 概率错误密钥恰好得到合法 PKCS#7，重复多个错误密钥使误判概率可忽略
        var allFailed = true;
        for (var t = 0; t < 4 && allFailed; t++)
        {
            var wrong = RandomNumberGenerator.GetBytes(16);
            var r = engine.Decrypt(cipher, new EngineRequest { Key = wrong });
            if (r.Success && r.Data!.SequenceEqual(Plain)) allFailed = false;
        }
        Assert.True(allFailed);
    }

    [Fact]
    public void Xxtea_RoundTrip()
    {
        var plain = Encoding.ASCII.GetBytes("%PDF-1.7\nXXTEA block cipher payload, length is a multiple of four!!");
        if (plain.Length % 4 != 0) plain = plain.Concat(Enumerable.Repeat((byte)' ', 4 - plain.Length % 4)).ToArray();
        Assert.Equal(0, plain.Length % 4);
        var k = KeyWords(KeyHex, false);
        var v = new uint[plain.Length / 4];
        for (var i = 0; i < v.Length; i++) v[i] = Read(plain.AsSpan(i * 4, 4), false);
        XteaEngine.XxteaEncrypt(v, k);
        var cipher = new byte[plain.Length];
        for (var i = 0; i < v.Length; i++) Write(cipher.AsSpan(i * 4, 4), v[i], false);
        Assert.NotEqual(plain, cipher);

        var engine = new XteaEngine();
        var result = engine.Decrypt(cipher, new EngineRequest
        {
            Key = Hex.Parse(KeyHex),
            Options = new Dictionary<string, string> { ["algorithm"] = "xxtea" }
        });
        Assert.True(result.Success, result.Message);
        Assert.Equal(plain, result.Data);
    }

    [Fact]
    public void Xtea_DerivesKeyWithMd5()
    {
        var k = MD5.HashData(Encoding.UTF8.GetBytes("secret-pass"));
        var kw = new uint[4];
        for (var i = 0; i < 4; i++) kw[i] = Read(k.AsSpan(i * 4, 4), false);
        var cipher = EncryptXtea(Plain, kw, tea: false, cycles: 32, cbc: false, iv: null, bigEndian: false);
        var engine = new XteaEngine();
        var result = engine.Decrypt(cipher, new EngineRequest
        {
            Passphrase = "secret-pass",
            Options = new Dictionary<string, string> { ["keyDerivation"] = "md5" }
        });
        Assert.True(result.Success, result.Message);
        Assert.Equal(Plain, result.Data);
    }
}

public class AesAndRecoveryV103Tests
{
    private static readonly byte[] Plain = Encoding.UTF8.GetBytes("%PDF-1.7\nOpenUnlocker AES preset / KDF test payload \n" + new string('Z', 100));

    private static byte[] AesEncrypt(byte[] plain, byte[] key, CipherMode mode, byte[] iv, PaddingMode padding)
    {
        using var aes = Aes.Create();
        aes.Key = key;
        return mode switch
        {
            CipherMode.ECB => aes.EncryptEcb(plain, padding),
            CipherMode.CBC => aes.EncryptCbc(plain, iv, padding),
            _ => throw new NotSupportedException(),
        };
    }

    [Fact]
    public void CryptoPrimitives_Sha384_KnownVector()
    {
        var derived = CryptoPrimitives.DeriveKey(Encoding.ASCII.GetBytes("abc"), "sha384", 48);
        Assert.Equal("cb00753f45a35e8bb5a03d699ac65007272c32ab0eded1631a8b605a43ff5bed8086072ba1e7cc2358baeca134c825a7", Convert.ToHexString(derived).ToLowerInvariant());
    }

    [Fact]
    public void CryptoPrimitives_Pbkdf2Sha512_MatchesBcl()
    {
        var salt = Hex.Parse("0011223344556677")!;
        var derived = CryptoPrimitives.DeriveKey(Encoding.UTF8.GetBytes("pass"), "pbkdf2-sha512", 32, salt, 2000);
        var expected = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes("pass"), salt, 2000, HashAlgorithmName.SHA512, 32);
        Assert.Equal(expected, derived);
    }

    [Fact]
    public void Aes_Sha384Derivation_And_Pbkdf2Sha512_Base64Salt()
    {
        var pass = "P@ssw0rd-中文";
        var material = Encoding.UTF8.GetBytes(pass);
        var engine = new AesKeyEngine();

        // sha384 -> 截断 32 字节，AES-256-CBC + 密文前缀 IV
        var key384 = CryptoPrimitives.DeriveKey(material, "sha384", 32);
        var iv1 = RandomNumberGenerator.GetBytes(16);
        var body1 = AesEncrypt(Plain, key384, CipherMode.CBC, iv1, PaddingMode.PKCS7);
        var r1 = engine.Decrypt(iv1.Concat(body1).ToArray(), new EngineRequest
        {
            Passphrase = pass,
            Options = new Dictionary<string, string>
            {
                ["keyBits"] = "256", ["keyDerivation"] = "sha384", ["ivSource"] = "prefix", ["padding"] = "pkcs7",
            }
        });
        Assert.True(r1.Success, r1.Message);
        Assert.Equal(Plain, r1.Data);

        // pbkdf2-sha512 + Base64 盐，AES-256-CBC + 全零 IV
        var salt = RandomNumberGenerator.GetBytes(16);
        var keyPbk = Rfc2898DeriveBytes.Pbkdf2(material, salt, 5000, HashAlgorithmName.SHA512, 32);
        var body2 = AesEncrypt(Plain, keyPbk, CipherMode.CBC, new byte[16], PaddingMode.PKCS7);
        var r2 = engine.Decrypt(body2, new EngineRequest
        {
            Passphrase = pass,
            Options = new Dictionary<string, string>
            {
                ["keyDerivation"] = "pbkdf2-sha512", ["saltHex"] = Convert.ToBase64String(salt), ["saltFormat"] = "base64",
                ["iterations"] = "5000", ["ivSource"] = "zeros", ["padding"] = "pkcs7",
            }
        });
        Assert.True(r2.Success, r2.Message);
        Assert.Equal(Plain, r2.Data);
    }

    [Fact]
    public void Aes_HiddenTearPreset_OverridesFormOptions()
    {
        var pass = "hiddentear-demo";
        var key = MD5.HashData(Encoding.UTF8.GetBytes(pass));
        var cipher = AesEncrypt(Plain, key, CipherMode.CBC, new byte[16], PaddingMode.PKCS7);

        var engine = new AesKeyEngine();
        var result = engine.Decrypt(cipher, new EngineRequest
        {
            Passphrase = pass,
            Options = new Dictionary<string, string>
            {
                // 故意给出与预设冲突的表单值：preset 应覆盖它们
                ["preset"] = "hiddentear", ["mode"] = "ECB", ["keyBits"] = "256", ["keyDerivation"] = "sha512", ["ivSource"] = "fixed",
            }
        });
        Assert.True(result.Success, result.Message);
        Assert.Equal(Plain, result.Data);
    }

    [Fact]
    public void RsaUnwrap_AutoPadding_FindsOaepSha512()
    {
        using var rsa = RSA.Create(2048);
        var pem = rsa.ExportPkcs8PrivateKeyPem();
        var sessionKey = RandomNumberGenerator.GetBytes(32);
        var blob = rsa.Encrypt(sessionKey, RSAEncryptionPadding.OaepSHA512);

        var engine = new RsaKeyUnwrapEngine();
        var result = engine.Recover(blob, new EngineRequest { PrivateKeyText = pem });
        Assert.True(result.Success, result.Message);
        Assert.Equal(sessionKey, result.KeyOut);
        Assert.Contains("oaep-sha512", result.Message);
        Assert.Contains("自动尝试", result.Message);
    }

    [Fact]
    public void RsaUnwrap_AcceptsBase64DerPrivateKey()
    {
        using var rsa = RSA.Create(2048);
        var derBase64 = Convert.ToBase64String(rsa.ExportPkcs8PrivateKey());
        var sessionKey = RandomNumberGenerator.GetBytes(32);
        var blob = rsa.Encrypt(sessionKey, RSAEncryptionPadding.Pkcs1);

        var engine = new RsaKeyUnwrapEngine();
        var result = engine.Recover(blob, new EngineRequest { PrivateKeyText = derBase64 });
        Assert.True(result.Success, result.Message);
        Assert.Equal(sessionKey, result.KeyOut);
    }

    [Fact]
    public void KeySearch_FindsAesKey_WithIvSuffixLayout()
    {
        var dump = new byte[64 * 1024];
        RandomNumberGenerator.Fill(dump);
        var key = RandomNumberGenerator.GetBytes(32);
        const int offset = 0x3010;
        key.CopyTo(dump, offset);

        var plain = Encoding.ASCII.GetBytes("%PDF-1.7\n" + new string('Q', 55)); // 64 bytes
        var iv = RandomNumberGenerator.GetBytes(16);
        var body = AesEncrypt(plain, key, CipherMode.CBC, iv, PaddingMode.None);
        var cipher = body.Concat(iv).ToArray(); // IV 放在密文末尾

        var engine = new KeySearchEngine();
        var result = engine.Recover(dump, new EngineRequest
        {
            CipherSample = cipher,
            Options = new Dictionary<string, string>
            {
                ["step"] = "16", ["maxScanMb"] = "1", ["algorithms"] = "aes", ["keySizes"] = "32", ["cipherLayout"] = "iv-suffix",
            }
        });
        Assert.True(result.Success, result.Message);
        Assert.Equal(key, result.KeyOut);
    }
}

public class SignatureAndReportV103Tests
{
    [Fact]
    public void Signature_RecognizesNewFormats()
    {
        Assert.Equal("WebP", FileSignatureInspector.Identify(Encoding.ASCII.GetBytes("RIFF\u0024\u0000\u0000\u0000WEBPVP8 \u0000\u0000\u0000\u0000")));
        Assert.Equal("MKV/WebM", FileSignatureInspector.Identify(new byte[] { 0x1A, 0x45, 0xDF, 0xA3, 0x93, 0x42, 0x82, 0x88 }));
        Assert.Equal("FLAC", FileSignatureInspector.Identify(new byte[] { 0x66, 0x4C, 0x61, 0x43, 0x00, 0x00, 0x00, 0x22 }));
        Assert.Equal("AVIF", FileSignatureInspector.Identify(Encoding.ASCII.GetBytes("\u0000\u0000\u0000\u001cftypavif\u0000\u0000\u0000\u0000")));
        Assert.Equal("HEIC", FileSignatureInspector.Identify(Encoding.ASCII.GetBytes("\u0000\u0000\u0000\u0018ftypheic\u0000\u0000\u0000\u0000")));
        Assert.Equal("LNK", FileSignatureInspector.Identify(new byte[] { 0x4C, 0x00, 0x00, 0x00, 0x01, 0x14, 0x02, 0x00, 0x00, 0x00 }));
        Assert.Equal("PEM 密钥/证书", FileSignatureInspector.Identify(Encoding.ASCII.GetBytes("-----BEGIN PRIVATE KEY-----\nMIIE")));
        Assert.True(FileSignatureInspector.Score(new byte[] { 0x1A, 0x45, 0xDF, 0xA3, 0x93, 0x42, 0x82, 0x88 }) > 0.9);
    }

    [Fact]
    public void LooksPlausiblePrefix_CoversScoreHits()
    {
        // 所有 Score 能给出正分的短样本，其前 8 字节都应能通过预筛
        var samples = new[]
        {
            "%PDF-1.7\n hello world", "GIF89a\u0001\u0000\u0001\u0000",
            "Rar!\u001A\u0007\u0000", "PK\u0003\u0004\u0014\u0000\u0000\u0000", "{\\rtf1\\ansi", "-----BEGIN CERTIFICATE-----\n",
            "\u00EF\u00BB\u00BF\u00E4\u00BD\u00A0\u00E5\u00A5\u00BD hello",
            "\u001A\u0045\u00DF\u00A3\u0093\u0042\u0082\u0088", "fLaC\u0000\u0000\u0000\u0022",
        };
        foreach (var s in samples)
        {
            var bytes = Encoding.Latin1.GetBytes(s);
            Assert.True(FileSignatureInspector.Score(bytes) > 0, $"Score 应命中：{s}");
            Assert.True(FileSignatureInspector.LooksPlausiblePrefix(bytes), $"预筛应放行：{s}");
        }
        // 结构完整的 PE（MZ + e_lfanew + PE\0\0）是 Score 的命中项，预筛必须放行
        var pe = new byte[0x60];
        pe[0] = (byte)'M'; pe[1] = (byte)'Z';
        pe[0x3C] = 0x40;
        pe[0x40] = (byte)'P'; pe[0x41] = (byte)'E';
        Assert.True(FileSignatureInspector.Score(pe) > 0.9);
        Assert.True(FileSignatureInspector.LooksPlausiblePrefix(pe));

        // UTF-16 BOM 文本不在 Score 的命中集合内，但预筛也应放行，让候选进入完整评分
        Assert.True(FileSignatureInspector.LooksPlausiblePrefix(Encoding.Latin1.GetBytes("\u00FF\u00FEh\u0000e\u0000l\u0000l\u0000o\u0000")));

        var random = new byte[] { 0x91, 0x02, 0xFA, 0x33, 0xC7, 0x18, 0x6E, 0xD4 };
        Assert.False(FileSignatureInspector.LooksPlausiblePrefix(random));
    }

    [Fact]
    public void ShortMagics_RequireStructuralValidation()
    {
        // 2 字节密钥暴破可以稳定把任意文件头变成 "BM" / "MZ"；仅凭前缀不得计分
        var rnd = new byte[256];
        new Random(20261223).NextBytes(rnd);

        var bmJunk = (byte[])rnd.Clone();
        bmJunk[0] = (byte)'B'; bmJunk[1] = (byte)'M';
        bmJunk[6] = 0x7F; // 保留字段非零 → 不是合法 BMP
        Assert.True(FileSignatureInspector.Score(bmJunk) < 0.5, $"BM 垃圾不应得分：{FileSignatureInspector.Score(bmJunk):0.00}");
        Assert.NotEqual("BMP", FileSignatureInspector.Identify(bmJunk));

        var mzJunk = (byte[])rnd.Clone();
        mzJunk[0] = (byte)'M'; mzJunk[1] = (byte)'Z';
        mzJunk[0x3C] = 0xFF; mzJunk[0x3D] = 0xFF; mzJunk[0x3E] = 0xFF; mzJunk[0x3F] = 0x7F; // e_lfanew 越界
        Assert.True(FileSignatureInspector.Score(mzJunk) < 0.5);
        Assert.NotEqual("MZ/EXE/DLL", FileSignatureInspector.Identify(mzJunk));

        var gzJunk = (byte[])rnd.Clone();
        gzJunk[0] = 0x1F; gzJunk[1] = 0x8B; gzJunk[2] = 0x08; gzJunk[3] = 0xE0; // 保留标志位非 0
        Assert.True(FileSignatureInspector.Score(gzJunk) < 0.5);
        Assert.True(FileSignatureInspector.StrongScore(gzJunk) == 0);
        Assert.NotEqual("GZIP", FileSignatureInspector.Identify(gzJunk));

        var id3Junk = (byte[])rnd.Clone();
        id3Junk[0] = (byte)'I'; id3Junk[1] = (byte)'D'; id3Junk[2] = (byte)'3';
        id3Junk[6] = 0xFF; // syncsafe 字节最高位必须为 0
        Assert.True(FileSignatureInspector.Score(id3Junk) < 0.5);
        Assert.NotEqual("MP3(ID3)", FileSignatureInspector.Identify(id3Junk));

        // 结构自洽的真实格式仍应被高分识别
        var bmp = new byte[64];
        bmp[0] = (byte)'B'; bmp[1] = (byte)'M';
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(bmp.AsSpan(2, 4), 64);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(bmp.AsSpan(10, 4), 54);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(bmp.AsSpan(14, 4), 40);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(bmp.AsSpan(18, 4), 1);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(bmp.AsSpan(22, 4), 1);
        Assert.True(FileSignatureInspector.Score(bmp) > 0.88, $"合法 BMP 应高分：{FileSignatureInspector.Score(bmp):0.00}");
        Assert.Equal("BMP", FileSignatureInspector.Identify(bmp));

        var pe = new byte[0x100];
        pe[0] = (byte)'M'; pe[1] = (byte)'Z';
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(pe.AsSpan(0x3C, 4), 0x40);
        pe[0x40] = (byte)'P'; pe[0x41] = (byte)'E';
        Assert.True(FileSignatureInspector.Score(pe) > 0.88);
        Assert.Equal("MZ/EXE/DLL", FileSignatureInspector.Identify(pe));

        var gz = new byte[32];
        gz[0] = 0x1F; gz[1] = 0x8B; gz[2] = 0x08; gz[3] = 0x00;
        Assert.True(FileSignatureInspector.Score(gz) > 0.88);
        Assert.Equal("GZIP", FileSignatureInspector.Identify(gz));

        var id3 = new byte[32];
        Encoding.ASCII.GetBytes("ID3").CopyTo(id3, 0);
        id3[3] = 4; id3[4] = 0; id3[5] = 0; id3[9] = 10; // 标签体 10 字节
        Assert.True(FileSignatureInspector.Score(id3) > 0.88);
        Assert.Equal("MP3(ID3)", FileSignatureInspector.Identify(id3));

        var bz = new byte[32];
        Encoding.ASCII.GetBytes("BZh91AY&SY").CopyTo(bz, 0);
        Assert.True(FileSignatureInspector.Score(bz) > 0.88);
        Assert.Equal("BZIP2", FileSignatureInspector.Identify(bz));
    }

    [Fact]
    public void ReportExporter_MarkdownAndJson()
    {
        var report = new ScanReport
        {
            RootPath = @"D:\Encrypted",
            StartedAt = new DateTimeOffset(2026, 12, 21, 10, 0, 0, TimeSpan.FromHours(8)),
            Elapsed = TimeSpan.FromSeconds(1.5),
            FilesInspected = 120,
            BytesInspected = 10 * 1024 * 1024,
            Notes = { "跳过 2 个无权限文件" },
            Findings =
            {
                new ScanFinding { FullPath = @"D:\Encrypted\a.pdf.xorist", FileName = "a.pdf.xorist", Length = 2048, Extension = ".xorist", Kind = "encrypted", FamilyId = "wannacry", FamilyName = "WannaCry", Confidence = 0.9, Status = "partial" },
                new ScanFinding { FullPath = @"D:\Encrypted\@Please_Read_Me@.txt", FileName = "@Please_Read_Me@.txt", Length = 100, Kind = "note", FamilyId = "wannacry", FamilyName = "WannaCry", Confidence = 0.85, Status = "partial" },
            },
            Families =
            {
                new FamilyHit { FamilyId = "wannacry", FamilyName = "WannaCry", Status = "partial", Algorithm = "AES-128-CBC | RSA-2048", Tool = "WanaKiwi", Url = "https://github.com/gentilkiwi/wanakiwi", FileCount = 1, TotalBytes = 2048, Extensions = { ".wncry" }, Notes = "重启后不可恢复" },
            },
        };

        var md = ReportExporter.ToMarkdown(report);
        Assert.Contains("# OpenUnlocker 扫描报告", md);
        Assert.Contains("| WannaCry | 部分可解 | 1 | 2.0 KB | AES-128-CBC \\| RSA-2048 | [WanaKiwi](https://github.com/gentilkiwi/wanakiwi) |", md);
        Assert.Contains("a.pdf.xorist", md);
        Assert.Contains("跳过 2 个无权限文件", md);

        var json = ReportExporter.ToJson(report);
        Assert.Contains("\"FamilyName\": \"WannaCry\"", json);
        Assert.Contains("a.pdf.xorist", json);
    }
}