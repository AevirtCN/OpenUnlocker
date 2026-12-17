// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using System.Security.Cryptography;
using System.Text;
using OpenUnlocker.Core.Engines;
using OpenUnlocker.Core.Models;
using OpenUnlocker.Core.Util;
using Xunit;

namespace OpenUnlocker.Core.Tests;

public class XorEngineTests
{
    private static readonly byte[] PdfPlain = Encoding.ASCII.GetBytes("%PDF-1.7\n1 0 obj\n<< /Type /Catalog >>\nendobj\n%%EOF\n");

    [Fact]
    public void BruteForce_FindsSingleByteKey()
    {
        const byte key = 0x5A;
        var cipher = PdfPlain.Select(b => (byte)(b ^ key)).ToArray();
        var engine = new XorBruteForceEngine();
        var result = engine.Decrypt(cipher, new EngineRequest());
        Assert.True(result.Success, result.Message);
        Assert.Equal(PdfPlain, result.Data);
        Assert.Contains("5a", result.Message);
        Assert.True(result.Confidence > 0.9);
    }

    [Fact]
    public void BruteForce_FindsTwoByteKey()
    {
        var key = new byte[] { 0xBE, 0xEF };
        var cipher = CryptoPrimitives.ApplyKeystream(PdfPlain, key, "xor", true);
        var engine = new XorBruteForceEngine();
        var result = engine.Decrypt(cipher, new EngineRequest
        {
            Options = new Dictionary<string, string> { ["maxKeyLength"] = "2", ["minScore"] = "0.9" }
        });
        Assert.True(result.Success, result.Message);
        Assert.Equal(PdfPlain, result.Data);
        Assert.Contains("beef", result.Message);
    }

    [Fact]
    public void BruteForce_FailsOnRandomData()
    {
        var random = new byte[4096];
        RandomNumberGenerator.Fill(random);
        var engine = new XorBruteForceEngine();
        var result = engine.Decrypt(random, new EngineRequest
        {
            Options = new Dictionary<string, string> { ["minScore"] = "0.95" }
        });
        Assert.False(result.Success);
    }

    [Fact]
    public void Keyed_XorAddSub_AreInverseOfEncryption()
    {
        var key = new byte[] { 0x11, 0x22, 0x33, 0x44, 0x55 };
        var engine = new XorKeyedEngine();

        // xor
        var c1 = CryptoPrimitives.ApplyKeystream(PdfPlain, key, "xor", true);
        var r1 = engine.Decrypt(c1, new EngineRequest { Key = key });
        Assert.True(r1.Success);
        Assert.Equal(PdfPlain, r1.Data);

        // add: c = p + k  =>  decrypt with mode=add
        var c2 = new byte[PdfPlain.Length];
        for (var i = 0; i < PdfPlain.Length; i++) c2[i] = (byte)(PdfPlain[i] + key[i % key.Length]);
        var r2 = engine.Decrypt(c2, new EngineRequest
        {
            Key = key,
            Options = new Dictionary<string, string> { ["mode"] = "add" }
        });
        Assert.True(r2.Success, r2.Message);
        Assert.Equal(PdfPlain, r2.Data);

        // sub: c = p - k  =>  decrypt with mode=sub
        var c3 = new byte[PdfPlain.Length];
        for (var i = 0; i < PdfPlain.Length; i++) c3[i] = (byte)(PdfPlain[i] - key[i % key.Length]);
        var r3 = engine.Decrypt(c3, new EngineRequest
        {
            Key = key,
            Options = new Dictionary<string, string> { ["mode"] = "sub" }
        });
        Assert.True(r3.Success, r3.Message);
        Assert.Equal(PdfPlain, r3.Data);
    }

    [Fact]
    public void Keyed_ParsesHexFromPassphrase_WhenNoRawKey()
    {
        var engine = new XorKeyedEngine();
        var cipher = CryptoPrimitives.ApplyKeystream(PdfPlain, new byte[] { 0xAB }, "xor", true);
        var result = engine.Decrypt(cipher, new EngineRequest
        {
            Passphrase = "0xAB",
            Options = new Dictionary<string, string> { ["keyFormat"] = "hex" }
        });
        Assert.True(result.Success, result.Message);
        Assert.Equal(PdfPlain, result.Data);
    }
}

public class KeystreamRecoveryTests
{
    [Fact]
    public void RecoversPeriodicXorKeystreamFromKnownPair()
    {
        var key = new byte[] { 0x10, 0x20, 0x30, 0x40 };
        var original = Encoding.UTF8.GetBytes("%PDF-1.4\n" + new string('A', 300));
        var encrypted = CryptoPrimitives.ApplyKeystream(original, key, "xor", true);

        const int sampleLen = 64;
        var engine = new KeystreamRecoveryEngine();
        var result = engine.Decrypt(encrypted, new EngineRequest
        {
            KnownPlaintext = original.Take(sampleLen).ToArray(),
            KnownCiphertext = encrypted.Take(sampleLen).ToArray(),
        });

        Assert.True(result.Success, result.Message);
        Assert.Equal(original, result.Data);
    }

    [Fact]
    public void RecoversAddKeystream_ForDifferentCiphertext()
    {
        // 模拟固定 keystream 的 ADD 型加密（非周期，样本长度需覆盖被还原部分）
        var plain = Encoding.ASCII.GetBytes("%PDF-1.6\nhello world, this is a test document body.");
        var ks = new byte[plain.Length];
        for (var i = 0; i < ks.Length; i++) ks[i] = (byte)(i * 7 + 3);
        var cipher = new byte[plain.Length];
        for (var i = 0; i < plain.Length; i++) cipher[i] = (byte)(plain[i] + ks[i]);

        var engine = new KeystreamRecoveryEngine();
        var result = engine.Decrypt(cipher, new EngineRequest
        {
            KnownPlaintext = plain,
            KnownCiphertext = cipher,
            Options = new Dictionary<string, string> { ["mode"] = "add" }
        });
        Assert.True(result.Success, result.Message);
        Assert.Equal(plain, result.Data);
    }

    [Fact]
    public void Fails_WithoutSamples()
    {
        var engine = new KeystreamRecoveryEngine();
        var result = engine.Decrypt(new byte[] { 1, 2, 3 }, new EngineRequest());
        Assert.False(result.Success);
    }
}