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

public class AesEngineTests
{
    private static readonly byte[] Key = Enumerable.Range(0, 32).Select(i => (byte)i).ToArray();
    private static readonly byte[] Iv = Enumerable.Range(0x10, 16).Select(i => (byte)i).ToArray();

    private static byte[] Pkcs7Pad(byte[] data)
    {
        var pad = 16 - data.Length % 16;
        var result = new byte[data.Length + pad];
        data.CopyTo(result, 0);
        for (var i = data.Length; i < result.Length; i++) result[i] = (byte)pad;
        return result;
    }

    [Fact]
    public void Cbc_RawKey_IvPrefix_RoundTrips()
    {
        var plain = Encoding.UTF8.GetBytes("%PDF-1.7\n" + string.Concat(Enumerable.Repeat("OpenUnlocker test body. ", 20)));
        using var aes = Aes.Create();
        aes.Key = Key;
        var cipher = aes.EncryptCbc(Pkcs7Pad(plain), Iv, PaddingMode.None);
        var withIv = Iv.Concat(cipher).ToArray();

        var engine = new AesKeyEngine();
        var result = engine.Decrypt(withIv, new EngineRequest
        {
            Key = Key,
            Options = new Dictionary<string, string>
            {
                ["mode"] = "CBC", ["keyBits"] = "256", ["ivSource"] = "prefix", ["padding"] = "pkcs7"
            }
        });
        Assert.True(result.Success, result.Message);
        Assert.Equal(plain, result.Data);
    }

    [Fact]
    public void WrongKey_FailsPkcs7Validation()
    {
        var plain = Encoding.UTF8.GetBytes("some secret content that is long enough");
        using var aes = Aes.Create();
        aes.Key = Key;
        var cipher = aes.EncryptCbc(Pkcs7Pad(plain), new byte[16], PaddingMode.None);
        var wrong = (byte[])Key.Clone();
        wrong[0] ^= 0xFF;

        var engine = new AesKeyEngine();
        var result = engine.Decrypt(cipher, new EngineRequest
        {
            Key = wrong,
            Options = new Dictionary<string, string> { ["mode"] = "CBC", ["ivSource"] = "zeros", ["padding"] = "pkcs7" }
        });
        Assert.False(result.Success);
        Assert.Contains("填充", result.Message);
    }

    [Fact]
    public void Md5Derivation_MatchesMd5OfPassphrase()
    {
        var pass = Encoding.UTF8.GetBytes("hiddentear");
        var md5 = MD5.HashData(pass);
        var plain = Encoding.ASCII.GetBytes("%PDF-1.4\n" + new string('x', 100));
        using var aes = Aes.Create();
        aes.Key = md5;
        var cipher = aes.EncryptCbc(Pkcs7Pad(plain), new byte[16], PaddingMode.None);

        var engine = new AesKeyEngine();
        var result = engine.Decrypt(cipher, new EngineRequest
        {
            Key = pass,
            Options = new Dictionary<string, string>
            {
                ["mode"] = "CBC", ["keyBits"] = "128", ["keyDerivation"] = "md5", ["ivSource"] = "zeros", ["padding"] = "pkcs7"
            }
        });
        Assert.True(result.Success, result.Message);
        Assert.Equal(plain, result.Data);
    }

    [Fact]
    public void Pbkdf2Sha256_MatchesFrameworkImplementation()
    {
        var pass = Encoding.UTF8.GetBytes("password123");
        var salt = Encoding.UTF8.GetBytes("somesalt");
        var derived = Rfc2898DeriveBytes.Pbkdf2(pass, salt, 4096, HashAlgorithmName.SHA256, 32);
        var plain = Encoding.ASCII.GetBytes("%PDF-1.5\n" + new string('y', 64));
        using var aes = Aes.Create();
        aes.Key = derived;
        var cipher = aes.EncryptCbc(Pkcs7Pad(plain), new byte[16], PaddingMode.None);

        var engine = new AesKeyEngine();
        var result = engine.Decrypt(cipher, new EngineRequest
        {
            Key = pass,
            Options = new Dictionary<string, string>
            {
                ["mode"] = "CBC", ["keyBits"] = "256", ["keyDerivation"] = "pbkdf2-sha256",
                ["saltHex"] = Hex.ToHex(salt), ["iterations"] = "4096", ["ivSource"] = "zeros", ["padding"] = "pkcs7"
            }
        });
        Assert.True(result.Success, result.Message);
        Assert.Equal(plain, result.Data);
    }

    [Fact]
    public void Ctr_MatchesNistSp80038aVector()
    {
        // SP 800-38A F.5.1 CTR-AES128.Encrypt
        var key = Hex.Parse("2b7e151628aed2a6abf7158809cf4f3c")!;
        var iv = Hex.Parse("f0f1f2f3f4f5f6f7f8f9fafbfcfdfeff")!;
        var plain = Hex.Parse("6bc1bee22e409f96e93d7e117393172a")!;
        var expected = Hex.Parse("874d6191b620e3261bef6864990db6ce")!;
        var cipher = AesKeyEngine.AesCtrCrypt(plain, key, iv);
        Assert.Equal(expected, cipher);
        Assert.Equal(plain, AesKeyEngine.AesCtrCrypt(cipher, key, iv));
    }

    [Fact]
    public void Cfb128_MatchesNistSp80038aVector()
    {
        // SP 800-38A F.3.13 CFB128-AES128.Encrypt (first block)
        var key = Hex.Parse("2b7e151628aed2a6abf7158809cf4f3c")!;
        var iv = Hex.Parse("000102030405060708090a0b0c0d0e0f")!;
        var plain = Hex.Parse("6bc1bee22e409f96e93d7e117393172a")!;
        var expected = Hex.Parse("3b3fd92eb72dad20333449f8e83cfb4a")!;
        Assert.Equal(expected, AesKeyEngine.AesCfb128Decrypt(plain, key, iv));
    }

    [Fact]
    public void Ecb_NoPadding_RoundTrips()
    {
        var plain = Encoding.ASCII.GetBytes("%PDF-1.7\nECB mode test payload 1234567890");
        using var aes = Aes.Create();
        aes.Key = Key;
        var cipher = aes.EncryptEcb(Pkcs7Pad(plain), PaddingMode.None);
        var engine = new AesKeyEngine();
        var result = engine.Decrypt(cipher, new EngineRequest
        {
            Key = Key,
            Options = new Dictionary<string, string> { ["mode"] = "ECB", ["padding"] = "pkcs7" }
        });
        Assert.True(result.Success, result.Message);
        Assert.Equal(plain, result.Data);
    }
}

public class Rc4Tests
{
    [Fact]
    public void Rc4_MatchesKnownVector()
    {
        // 经典 RC4 测试向量：Key="Key", Plaintext="Plaintext" -> BBF316E8D940AF0AD3
        var key = Encoding.ASCII.GetBytes("Key");
        var plain = Encoding.ASCII.GetBytes("Plaintext");
        var cipher = Rc4KeyEngine.Rc4Crypt(plain, key, 0);
        Assert.Equal("BBF316E8D940AF0AD3", Convert.ToHexString(cipher));
        Assert.Equal(plain, Rc4KeyEngine.Rc4Crypt(cipher, key, 0));
    }

    [Fact]
    public void Rc4_Drop_ChangesKeystream()
    {
        var key = Encoding.ASCII.GetBytes("Key");
        var plain = Encoding.ASCII.GetBytes("Plaintext");
        var a = Rc4KeyEngine.Rc4Crypt(plain, key, 0);
        var b = Rc4KeyEngine.Rc4Crypt(plain, key, 768);
        Assert.NotEqual(a, b);
        Assert.Equal(plain, Rc4KeyEngine.Rc4Crypt(b, key, 768));
    }

    [Fact]
    public void Rc4Engine_DecryptsPdfAndDetectsSignature()
    {
        var plain = Encoding.ASCII.GetBytes("%PDF-1.7\n" + new string('z', 200));
        var key = Encoding.UTF8.GetBytes("secret-key");
        var cipher = Rc4KeyEngine.Rc4Crypt(plain, key, 0);
        var engine = new Rc4KeyEngine();
        var result = engine.Decrypt(cipher, new EngineRequest { Key = key });
        Assert.True(result.Success, result.Message);
        Assert.Equal(plain, result.Data);
        Assert.True(result.Confidence > 0.9);
    }
}

public class KeyRecoveryTests
{
    [Fact]
    public void RsaUnwrap_Pkcs1AndOaep()
    {
        using var rsa = RSA.Create(2048);
        var pem = rsa.ExportPkcs8PrivateKeyPem();
        var sessionKey = RandomNumberGenerator.GetBytes(32);
        var engine = new RsaKeyUnwrapEngine();

        var blob1 = rsa.Encrypt(sessionKey, RSAEncryptionPadding.Pkcs1);
        var r1 = engine.Recover(blob1, new EngineRequest { PrivateKeyText = pem });
        Assert.True(r1.Success, r1.Message);
        Assert.Equal(sessionKey, r1.KeyOut);

        var blob2 = rsa.Encrypt(sessionKey, RSAEncryptionPadding.OaepSHA256);
        var r2 = engine.Recover(blob2, new EngineRequest
        {
            PrivateKeyText = pem,
            Options = new Dictionary<string, string> { ["padding"] = "oaep-sha256" }
        });
        Assert.True(r2.Success, r2.Message);
        Assert.Equal(sessionKey, r2.KeyOut);
    }

    [Fact]
    public void RsaUnwrap_WrongKeyFailsGracefully()
    {
        using var rsa = RSA.Create(2048);
        using var other = RSA.Create(2048);
        var engine = new RsaKeyUnwrapEngine();
        var blob = rsa.Encrypt(RandomNumberGenerator.GetBytes(32), RSAEncryptionPadding.Pkcs1);
        var result = engine.Recover(blob, new EngineRequest { PrivateKeyText = other.ExportPkcs8PrivateKeyPem() });
        Assert.False(result.Success);
        Assert.Contains("解包失败", result.Message);
    }

    private static byte[] EncryptEcb(byte[] key, byte[] plain)
    {
        using var aes = Aes.Create();
        aes.Key = key;
        return aes.EncryptEcb(plain, PaddingMode.None);
    }

    [Fact]
    public void KeySearch_FindsPlantedAesKey_WithKnownPlaintextHint()
    {
        var dump = new byte[64 * 1024];
        RandomNumberGenerator.Fill(dump);
        var key = RandomNumberGenerator.GetBytes(32);
        const int offset = 0x1010;
        key.CopyTo(dump, offset);

        var plain = Encoding.ASCII.GetBytes("%PDF-1.7\n" + new string('A', 55)); // 64 bytes
        var cipher = EncryptEcb(key, plain);
        var engine = new KeySearchEngine();
        var result = engine.Recover(dump, new EngineRequest
        {
            CipherSample = cipher,
            KnownPlaintext = plain.Take(24).ToArray(),
            Options = new Dictionary<string, string> { ["step"] = "16", ["maxScanMb"] = "1", ["algorithms"] = "aes" }
        });

        Assert.True(result.Success, result.Message);
        Assert.Equal(key, result.KeyOut);
        Assert.Contains(offset.ToString("X"), result.Message);
    }

    [Fact]
    public void KeySearch_FindsPlantedAesKey_BySignatureOnly()
    {
        var dump = new byte[64 * 1024];
        RandomNumberGenerator.Fill(dump);
        var key = RandomNumberGenerator.GetBytes(16);
        const int offset = 0x2000;
        key.CopyTo(dump, offset);

        var plain = Encoding.ASCII.GetBytes("%PDF-1.7\n" + new string('B', 55));
        var cipher = EncryptEcb(key, plain);
        var engine = new KeySearchEngine();
        var result = engine.Recover(dump, new EngineRequest
        {
            CipherSample = cipher,
            Options = new Dictionary<string, string>
            {
                ["step"] = "16", ["maxScanMb"] = "1", ["algorithms"] = "aes", ["keySizes"] = "16"
            }
        });

        Assert.True(result.Success, result.Message);
        Assert.Equal(key, result.KeyOut);
    }

    [Fact]
    public void KeySearch_FindsPlantedRc4Key()
    {
        var dump = new byte[32 * 1024];
        RandomNumberGenerator.Fill(dump);
        var key = RandomNumberGenerator.GetBytes(32);
        key.CopyTo(dump, 0x800);

        var plain = Encoding.ASCII.GetBytes("%PDF-1.7\n" + new string('C', 55));
        var cipher = Rc4KeyEngine.Rc4Crypt(plain, key, 0);
        var engine = new KeySearchEngine();
        var result = engine.Recover(dump, new EngineRequest
        {
            CipherSample = cipher,
            KnownPlaintext = plain.Take(32).ToArray(),
            Options = new Dictionary<string, string> { ["step"] = "16", ["maxScanMb"] = "1", ["algorithms"] = "rc4" }
        });

        Assert.True(result.Success, result.Message);
        Assert.Equal(key, result.KeyOut);
    }

    [Fact]
    public void KeySearch_ReturnsFailure_WhenNoKeyPresent()
    {
        var dump = new byte[32 * 1024];
        RandomNumberGenerator.Fill(dump);
        var cipher = EncryptEcb(RandomNumberGenerator.GetBytes(32), Encoding.ASCII.GetBytes("%PDF-1.7\n" + new string('D', 55)));
        var engine = new KeySearchEngine();
        var result = engine.Recover(dump, new EngineRequest
        {
            CipherSample = cipher,
            KnownPlaintext = Encoding.ASCII.GetBytes("%PDF-1.7\n"),
            Options = new Dictionary<string, string> { ["step"] = "16", ["maxScanMb"] = "1" }
        });
        Assert.False(result.Success);
    }

    [Fact]
    public void PemExtract_FindsPrivateKeyInDump()
    {
        using var rsa = RSA.Create(2048);
        var pem = rsa.ExportPkcs8PrivateKeyPem();
        var dump = new byte[4096];
        RandomNumberGenerator.Fill(dump);
        var all = dump.Concat(Encoding.ASCII.GetBytes(pem)).Concat(new byte[512]).ToArray();

        var engine = new PemExtractEngine();
        var result = engine.Recover(all, new EngineRequest());
        Assert.True(result.Success, result.Message);
        Assert.Contains("BEGIN PRIVATE KEY", result.ArtifactText);

        // 提取出的私钥可以继续解包
        var sessionKey = RandomNumberGenerator.GetBytes(32);
        var blob = rsa.Encrypt(sessionKey, RSAEncryptionPadding.OaepSHA1);
        var unwrap = new RsaKeyUnwrapEngine().Recover(blob, new EngineRequest
        {
            PrivateKeyText = result.ArtifactText,
            Options = new Dictionary<string, string> { ["padding"] = "oaep-sha1" }
        });
        Assert.True(unwrap.Success, unwrap.Message);
        Assert.Equal(sessionKey, unwrap.KeyOut);
    }
}