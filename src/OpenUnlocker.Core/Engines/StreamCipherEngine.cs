// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using System.Numerics;
using System.Text;
using OpenUnlocker.Core.Models;
using OpenUnlocker.Core.Util;

namespace OpenUnlocker.Core.Engines;

/// <summary>
/// 流密码解密引擎：ChaCha20（RFC 8439，12 字节或 8 字节 nonce）、XChaCha20（24 字节 nonce）与 Salsa20（8 字节 nonce）。
/// Salsa20 是 STOP/Djvu 等家族的核心原语，ChaCha20 / XChaCha20 被大量现代 RaaS 与开源锁文件器采用；
/// 当密钥、nonce 与计数器起始值已知（或密钥已由内存转储 / 密钥恢复引擎得到）时即可还原文件。
/// </summary>
public sealed class StreamCipherEngine : IFileDecryptEngine
{
    public string Id => "stream-cipher-key";
    public string Name => "ChaCha20 / XChaCha20 / Salsa20 流密码解密";
    public string Category => "Stream";
    public bool NeedsKeyMaterial => true;

    public string Description =>
        "使用 ChaCha20（RFC 8439，12 字节 nonce；也支持 DJB 8 字节 nonce + 64 位计数器）、XChaCha20（24 字节 nonce）或 Salsa20（8 字节 nonce）还原文件。" +
        "密钥可原始输入或经 MD5/SHA1/SHA256/SHA384/SHA512/PBKDF2 派生为 32 字节；需同时提供十六进制 nonce 与计数器起始值（多数实现从 0 开始，RFC 8439 加密从 1 开始）。" +
        "适用于 Salsa20 系（如 STOP/Djvu 离线密钥）以及拿到密钥材料的 ChaCha20/XChaCha20 加密器。";

    public IReadOnlyList<EngineOption> Options { get; } = new[]
    {
        new EngineOption { Key = "algorithm", Label = "算法", DefaultValue = "chacha20", Choices = new[] { "chacha20", "xchacha20", "salsa20" } },
        new EngineOption { Key = "keyDerivation", Label = "密钥派生", DefaultValue = "raw", Choices = CryptoPrimitives.Derivations, Help = "raw 表示把输入直接当作 32 字节原始密钥；其他方式会派生为 32 字节" },
        new EngineOption { Key = "nonceHex", Label = "Nonce（Hex，可空）", DefaultValue = "", Help = "chaCha20：12 字节（或 8 字节）；xchacha20：24 字节；salsa20：8 字节；留空则全零" },
        new EngineOption { Key = "counter", Label = "初始计数器（块序号）", DefaultValue = "0" },
        new EngineOption { Key = "saltHex", Label = "PBKDF2 盐（Hex，可空）", DefaultValue = "" },
        new EngineOption { Key = "iterations", Label = "PBKDF2 迭代次数", DefaultValue = "1000" },
    };

    public EngineResult Decrypt(byte[] data, EngineRequest request)
    {
        if (data.Length == 0) return EngineResult.Fail("输入文件为空");

        var alg = request.GetOption("algorithm", "chacha20").ToLowerInvariant();
        if (alg is not ("chacha20" or "xchacha20" or "salsa20"))
            return EngineResult.Fail("算法只能是 chacha20 / xchacha20 / salsa20");

        var material = request.Key is { Length: > 0 }
            ? request.Key
            : (!string.IsNullOrEmpty(request.Passphrase) ? Encoding.UTF8.GetBytes(request.Passphrase) : null);
        if (material == null) return EngineResult.Fail("需要提供 32 字节密钥（Hex / Base64 / 文本）或口令");

        byte[] key;
        try
        {
            var derivation = request.GetOption("keyDerivation", "raw");
            if (derivation.Equals("raw", StringComparison.OrdinalIgnoreCase) && material.Length == 32)
            {
                key = material;
            }
            else
            {
                key = CryptoPrimitives.DeriveKey(material, derivation, 32, Hex.Parse(request.GetOption("saltHex", "")), request.GetInt("iterations", 1000));
            }
        }
        catch (ArgumentException ex)
        {
            return EngineResult.Fail(ex.Message + "（ChaCha20 / Salsa20 需要 32 字节密钥；若输入的是口令，请把“密钥派生”改为 md5/sha256/PBKDF2 等）");
        }

        var nonceHex = request.GetOption("nonceHex", "");
        byte[] nonce;
        if (nonceHex.Length == 0)
        {
            nonce = alg switch { "salsa20" => new byte[8], "xchacha20" => new byte[24], _ => new byte[12] };
        }
        else
        {
            nonce = Hex.Parse(nonceHex) ?? Array.Empty<byte>();
            if (nonce.Length == 0) return EngineResult.Fail("nonceHex 不是合法的十六进制");
        }

        if (alg == "chacha20" && nonce.Length is not (8 or 12))
            return EngineResult.Fail($"ChaCha20 的 nonce 必须是 8 或 12 字节（当前 {nonce.Length} 字节，{nonce.Length * 2} 位 Hex）");
        if (alg == "xchacha20" && nonce.Length != 24)
            return EngineResult.Fail($"XChaCha20 的 nonce 必须是 24 字节（当前 {nonce.Length} 字节）");
        if (alg == "salsa20" && nonce.Length != 8)
            return EngineResult.Fail($"Salsa20 的 nonce 必须是 8 字节（当前 {nonce.Length} 字节）");

        if (!ulong.TryParse(request.GetOption("counter", "0"), out var counter))
            return EngineResult.Fail("初始计数器必须是非负整数");
        // 12 字节 nonce（RFC 8439 ChaCha20 与 XChaCha20）的块计数器只有 32 位，超出的高位会被静默截断
        if ((alg == "chacha20" && nonce.Length == 12) || alg == "xchacha20")
        {
            if (counter > uint.MaxValue)
                return EngineResult.Fail("12 字节 nonce 的 ChaCha20 / XChaCha20 初始计数器只有 32 位（最大 4294967295）");
        }

        var plain = alg switch
        {
            "salsa20" => Salsa20Xor(data, key, nonce, counter),
            "xchacha20" => ChaCha20Xor(data, key, nonce, counter), // 24 字节 nonce 自动走 HChaCha20 子密钥路径
            _ => ChaCha20Xor(data, key, nonce, counter),
        };

        var score = FileSignatureInspector.Score(plain);
        var kind = FileSignatureInspector.Identify(plain);
        var message = kind != null
            ? $"解密完成（{alg}，计数器起始 {counter}）：输出文件头识别为 {kind}（签名置信度 {score:0.00}）"
            : "已按给定密钥 / nonce / 计数器执行流密码解密，但输出不是可识别的文件头，请核对算法、nonce、计数器与密钥派生方式";
        return EngineResult.Ok(plain, message, Math.Max(0.35, score));
    }

    // ───────────────────────────── ChaCha20 / XChaCha20 ─────────────────────────────

    /// <summary>
    /// ChaCha20 流密码（解密与加密同一运算）。nonce 为 12 字节（RFC 8439）、8 字节（DJB 64 位计数器 + 8 字节 nonce）
    /// 或 24 字节（XChaCha20：先用 HChaCha20 派生 32 字节子密钥）。
    /// </summary>
    public static byte[] ChaCha20Xor(byte[] data, byte[] key, byte[] nonce, ulong counter)
    {
        if (key.Length != 32) throw new ArgumentException("ChaCha20 需要 32 字节密钥");
        if (nonce.Length == 24)
        {
            var subKey = HChaCha20(key, nonce.AsSpan(0, 16));
            var n12 = new byte[12];
            Buffer.BlockCopy(nonce, 16, n12, 4, 8);
            return ChaCha20Xor(data, subKey, n12, counter);
        }
        if (nonce.Length != 8 && nonce.Length != 12)
            throw new ArgumentException("ChaCha20 nonce 必须是 8 / 12 / 24（XChaCha20）字节");

        var output = new byte[data.Length];
        Span<byte> block = stackalloc byte[64];
        for (long off = 0; off < data.Length; off += 64)
        {
            ChaCha20Block(key, counter + (ulong)(off / 64), nonce, block);
            var n = (int)Math.Min(64, data.Length - off);
            for (var i = 0; i < n; i++) output[off + i] = (byte)(data[off + i] ^ block[i]);
        }
        return output;
    }

    /// <summary>生成一个 64 字节 ChaCha20 密钥流块。</summary>
    internal static void ChaCha20Block(byte[] key, ulong counter, ReadOnlySpan<byte> nonce, Span<byte> out64)
    {
        Span<uint> state = stackalloc uint[16];
        Span<uint> w = stackalloc uint[16];
        state[0] = 0x61707865;
        state[1] = 0x3320646E;
        state[2] = 0x79622D32;
        state[3] = 0x6B206574;
        for (var i = 0; i < 8; i++) state[4 + i] = ReadU32LE(key.AsSpan(i * 4, 4));
        state[12] = (uint)counter;
        if (nonce.Length == 12)
        {
            state[13] = ReadU32LE(nonce[..4]);
            state[14] = ReadU32LE(nonce.Slice(4, 4));
            state[15] = ReadU32LE(nonce.Slice(8, 4));
        }
        else
        {
            state[13] = (uint)(counter >> 32);
            state[14] = ReadU32LE(nonce[..4]);
            state[15] = ReadU32LE(nonce.Slice(4, 4));
        }
        for (var i = 0; i < 16; i++) w[i] = state[i];

        for (var round = 0; round < 10; round++)
        {
            // 列轮
            ChaChaQuarterRound(ref w[0], ref w[4], ref w[8], ref w[12]);
            ChaChaQuarterRound(ref w[1], ref w[5], ref w[9], ref w[13]);
            ChaChaQuarterRound(ref w[2], ref w[6], ref w[10], ref w[14]);
            ChaChaQuarterRound(ref w[3], ref w[7], ref w[11], ref w[15]);
            // 对角轮
            ChaChaQuarterRound(ref w[0], ref w[5], ref w[10], ref w[15]);
            ChaChaQuarterRound(ref w[1], ref w[6], ref w[11], ref w[12]);
            ChaChaQuarterRound(ref w[2], ref w[7], ref w[8], ref w[13]);
            ChaChaQuarterRound(ref w[3], ref w[4], ref w[9], ref w[14]);
        }

        for (var i = 0; i < 16; i++) WriteU32LE(out64.Slice(i * 4, 4), unchecked(w[i] + state[i]));
    }

    private static void ChaChaQuarterRound(ref uint a, ref uint b, ref uint c, ref uint d)
    {
        unchecked
        {
            a += b; d ^= a; d = BitOperations.RotateLeft(d, 16);
            c += d; b ^= c; b = BitOperations.RotateLeft(b, 12);
            a += b; d ^= a; d = BitOperations.RotateLeft(d, 8);
            c += d; b ^= c; b = BitOperations.RotateLeft(b, 7);
        }
    }

    /// <summary>HChaCha20：由 32 字节密钥与 16 字节 nonce 派生 32 字节子密钥（XChaCha20 用）。</summary>
    internal static byte[] HChaCha20(byte[] key, ReadOnlySpan<byte> nonce16)
    {
        if (key.Length != 32) throw new ArgumentException("HChaCha20 需要 32 字节密钥");
        if (nonce16.Length != 16) throw new ArgumentException("HChaCha20 需要 16 字节 nonce");

        Span<uint> w = stackalloc uint[16];
        w[0] = 0x61707865;
        w[1] = 0x3320646E;
        w[2] = 0x79622D32;
        w[3] = 0x6B206574;
        for (var i = 0; i < 8; i++) w[4 + i] = ReadU32LE(key.AsSpan(i * 4, 4));
        w[12] = ReadU32LE(nonce16[..4]);
        w[13] = ReadU32LE(nonce16.Slice(4, 4));
        w[14] = ReadU32LE(nonce16.Slice(8, 4));
        w[15] = ReadU32LE(nonce16.Slice(12, 4));

        for (var round = 0; round < 10; round++)
        {
            ChaChaQuarterRound(ref w[0], ref w[4], ref w[8], ref w[12]);
            ChaChaQuarterRound(ref w[1], ref w[5], ref w[9], ref w[13]);
            ChaChaQuarterRound(ref w[2], ref w[6], ref w[10], ref w[14]);
            ChaChaQuarterRound(ref w[3], ref w[7], ref w[11], ref w[15]);
            ChaChaQuarterRound(ref w[0], ref w[5], ref w[10], ref w[15]);
            ChaChaQuarterRound(ref w[1], ref w[6], ref w[11], ref w[12]);
            ChaChaQuarterRound(ref w[2], ref w[7], ref w[8], ref w[13]);
            ChaChaQuarterRound(ref w[3], ref w[4], ref w[9], ref w[14]);
        }

        var subKey = new byte[32];
        WriteU32LE(subKey.AsSpan(0, 4), w[0]);
        WriteU32LE(subKey.AsSpan(4, 4), w[1]);
        WriteU32LE(subKey.AsSpan(8, 4), w[2]);
        WriteU32LE(subKey.AsSpan(12, 4), w[3]);
        WriteU32LE(subKey.AsSpan(16, 4), w[12]);
        WriteU32LE(subKey.AsSpan(20, 4), w[13]);
        WriteU32LE(subKey.AsSpan(24, 4), w[14]);
        WriteU32LE(subKey.AsSpan(28, 4), w[15]);
        return subKey;
    }

    // ───────────────────────────── Salsa20 ─────────────────────────────

    /// <summary>Salsa20 流密码（20 轮，8 字节 nonce + 64 位块计数器）。</summary>
    public static byte[] Salsa20Xor(byte[] data, byte[] key, byte[] nonce8, ulong counter)
    {
        if (key.Length != 32) throw new ArgumentException("Salsa20 需要 32 字节密钥");
        if (nonce8.Length != 8) throw new ArgumentException("Salsa20 需要 8 字节 nonce");

        var output = new byte[data.Length];
        Span<uint> state = stackalloc uint[16];
        Span<uint> x = stackalloc uint[16];
        Span<byte> block = stackalloc byte[64];

        state[0] = 0x61707865;
        for (var i = 0; i < 4; i++) state[1 + i] = ReadU32LE(key.AsSpan(i * 4, 4));
        state[5] = 0x3320646E;
        state[6] = ReadU32LE(nonce8.AsSpan(0, 4));
        state[7] = ReadU32LE(nonce8.AsSpan(4, 4));
        state[10] = 0x79622D32;
        for (var i = 0; i < 4; i++) state[11 + i] = ReadU32LE(key.AsSpan(16 + i * 4, 4));
        state[15] = 0x6B206574;

        for (long off = 0; off < data.Length; off += 64)
        {
            var blockCounter = counter + (ulong)(off / 64);
            state[8] = (uint)blockCounter;
            state[9] = (uint)(blockCounter >> 32);
            for (var i = 0; i < 16; i++) x[i] = state[i];

            for (var round = 0; round < 10; round++)
            {
                // 列轮
                SalsaQuarterRound(ref x[0], ref x[4], ref x[8], ref x[12]);
                SalsaQuarterRound(ref x[5], ref x[9], ref x[13], ref x[1]);
                SalsaQuarterRound(ref x[10], ref x[14], ref x[2], ref x[6]);
                SalsaQuarterRound(ref x[15], ref x[3], ref x[7], ref x[11]);
                // 行轮
                SalsaQuarterRound(ref x[0], ref x[1], ref x[2], ref x[3]);
                SalsaQuarterRound(ref x[5], ref x[6], ref x[7], ref x[4]);
                SalsaQuarterRound(ref x[10], ref x[11], ref x[8], ref x[9]);
                SalsaQuarterRound(ref x[15], ref x[12], ref x[13], ref x[14]);
            }

            for (var i = 0; i < 16; i++) WriteU32LE(block.Slice(i * 4, 4), unchecked(x[i] + state[i]));
            var n = (int)Math.Min(64, data.Length - off);
            for (var i = 0; i < n; i++) output[off + i] = (byte)(data[off + i] ^ block[i]);
        }
        return output;
    }

    private static void SalsaQuarterRound(ref uint a, ref uint b, ref uint c, ref uint d)
    {
        unchecked
        {
            b ^= BitOperations.RotateLeft(a + d, 7);
            c ^= BitOperations.RotateLeft(b + a, 9);
            d ^= BitOperations.RotateLeft(c + b, 13);
            a ^= BitOperations.RotateLeft(d + c, 18);
        }
    }

    private static uint ReadU32LE(ReadOnlySpan<byte> s) =>
        (uint)(s[0] | (s[1] << 8) | (s[2] << 16) | (s[3] << 24));

    private static void WriteU32LE(Span<byte> s, uint v)
    {
        s[0] = (byte)v;
        s[1] = (byte)(v >> 8);
        s[2] = (byte)(v >> 16);
        s[3] = (byte)(v >> 24);
    }
}