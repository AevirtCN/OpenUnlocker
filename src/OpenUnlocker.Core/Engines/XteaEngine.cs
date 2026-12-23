// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using System.Text;
using OpenUnlocker.Core.Models;
using OpenUnlocker.Core.Util;

namespace OpenUnlocker.Core.Engines;

/// <summary>
/// TEA / XTEA / XXTEA 解密引擎：128 位密钥（16 字节），TEA 与 XTEA 支持 ECB / CBC 与 PKCS#7 填充，
/// XXTEA 为整块算法（长度需为 4 的倍数）。大量早期勒索家族、开源锁文件器与自制工具使用硬编码的 XTEA 密钥。
/// </summary>
public sealed class XteaEngine : IFileDecryptEngine
{
    public string Id => "xtea-key";
    public string Name => "TEA / XTEA / XXTEA 密钥解密";
    public string Category => "XTEA";
    public bool NeedsKeyMaterial => true;

    private const uint Delta = 0x9E3779B9;

    public string Description =>
        "使用 128 位密钥按 TEA、XTEA（支持 32 / 64 轮、ECB / CBC、小端或大端字序、PKCS#7 / 零 / 无填充）或 XXTEA 还原文件。" +
        "密钥可直接输入原始 16 字节，也可由口令经 MD5 / SHA1 / SHA256 / PBKDF2 派生。" +
        "适用于硬编码 XTEA 密钥的早期勒索软件、开源锁文件器以及自制加密工具。";

    public IReadOnlyList<EngineOption> Options { get; } = new[]
    {
        new EngineOption { Key = "algorithm", Label = "算法", DefaultValue = "xtea", Choices = new[] { "xtea", "tea", "xxtea" } },
        new EngineOption { Key = "mode", Label = "分组模式（XXTEA 忽略）", DefaultValue = "ECB", Choices = new[] { "ECB", "CBC" } },
        new EngineOption { Key = "rounds", Label = "轮数（TEA/XTEA，32 或 64 轮）", DefaultValue = "32", Choices = new[] { "32", "64" } },
        new EngineOption { Key = "keyDerivation", Label = "密钥派生", DefaultValue = "raw", Choices = CryptoPrimitives.Derivations, Help = "raw 表示把输入直接当作 16 字节原始密钥" },
        new EngineOption { Key = "endian", Label = "字字节序", DefaultValue = "little", Choices = new[] { "little", "big" }, Help = "每个 32 位字按小端或大端解释" },
        new EngineOption { Key = "ivHex", Label = "CBC 初始向量（16 个 Hex 字符 = 8 字节）", DefaultValue = "0000000000000000" },
        new EngineOption { Key = "padding", Label = "填充（TEA/XTEA）", DefaultValue = "pkcs7", Choices = new[] { "pkcs7", "none", "zero" } },
        new EngineOption { Key = "saltHex", Label = "PBKDF2 盐（Hex，可空）", DefaultValue = "" },
        new EngineOption { Key = "iterations", Label = "PBKDF2 迭代次数", DefaultValue = "1000" },
    };

    public EngineResult Decrypt(byte[] data, EngineRequest request)
    {
        if (data.Length == 0) return EngineResult.Fail("输入文件为空");

        var alg = request.GetOption("algorithm", "xtea").ToLowerInvariant();
        if (alg is not ("xtea" or "tea" or "xxtea"))
            return EngineResult.Fail("算法只能是 xtea / tea / xxtea");

        var material = request.Key is { Length: > 0 }
            ? request.Key
            : (!string.IsNullOrEmpty(request.Passphrase) ? Encoding.UTF8.GetBytes(request.Passphrase) : null);
        if (material == null) return EngineResult.Fail("需要提供 16 字节密钥（Hex / Base64 / 文本）或口令");

        byte[] key;
        try
        {
            var derivation = request.GetOption("keyDerivation", "raw");
            if (derivation.Equals("raw", StringComparison.OrdinalIgnoreCase) && material.Length == 16)
            {
                key = material;
            }
            else
            {
                key = CryptoPrimitives.DeriveKey(material, derivation, 16, Hex.Parse(request.GetOption("saltHex", "")), request.GetInt("iterations", 1000));
            }
            if (key.Length != 16) return EngineResult.Fail($"密钥长度必须为 16 字节（当前 {key.Length} 字节）");
        }
        catch (ArgumentException ex)
        {
            return EngineResult.Fail(ex.Message + "（TEA / XTEA / XXTEA 需要 16 字节密钥；若输入的是口令，请把“密钥派生”改为 md5/sha1/sha256/PBKDF2 等）");
        }

        var k = new uint[4];
        var endianOpt = request.GetOption("endian", "little").ToLowerInvariant();
        if (endianOpt is not ("little" or "big")) return EngineResult.Fail("字字节序只能是 little / big");
        var bigEndian = endianOpt == "big";
        for (var i = 0; i < 4; i++) k[i] = ReadU32(key.AsSpan(i * 4, 4), bigEndian);

        byte[] plain;
        if (alg == "xxtea")
        {
            var xxPlain = XxteaDecryptBytes(data, k, bigEndian, out var xxErr);
            if (xxPlain == null) return EngineResult.Fail(xxErr);
            plain = xxPlain;
        }
        else
        {
            var mode = request.GetOption("mode", "ECB").ToUpperInvariant();
            if (mode is not ("ECB" or "CBC")) return EngineResult.Fail("分组模式只能是 ECB / CBC");
            var paddingOpt = request.GetOption("padding", "pkcs7").ToLowerInvariant();
            if (paddingOpt is not ("pkcs7" or "none" or "zero")) return EngineResult.Fail("填充只能是 pkcs7 / none / zero");
            if (data.Length % 8 != 0) return EngineResult.Fail($"密文长度（{data.Length}）不是 8 字节的倍数，无法按 TEA/XTEA 分组解密");

            uint[] kw = k;
            var cycles = Math.Clamp(request.GetInt("rounds", 32), 1, 256);
            var iv = Hex.Parse(request.GetOption("ivHex", "0000000000000000")) ?? Array.Empty<byte>();
            if (mode == "CBC" && iv.Length != 8) return EngineResult.Fail("CBC 初始向量必须是 8 字节（16 位 Hex）");

            var output = new byte[data.Length];
            var prevLo = mode == "CBC" ? ReadU32(iv.AsSpan(0, 4), bigEndian) : 0u;
            var prevHi = mode == "CBC" ? ReadU32(iv.AsSpan(4, 4), bigEndian) : 0u;
            for (var off = 0; off < data.Length; off += 8)
            {
                var v0 = ReadU32(data.AsSpan(off, 4), bigEndian);
                var v1 = ReadU32(data.AsSpan(off + 4, 4), bigEndian);
                var c0 = v0;
                var c1 = v1;
                if (alg == "xtea") XteaDecryptBlock(ref v0, ref v1, kw, cycles);
                else TeaDecryptBlock(ref v0, ref v1, kw, cycles);
                if (mode == "CBC")
                {
                    v0 ^= prevLo;
                    v1 ^= prevHi;
                    prevLo = c0;
                    prevHi = c1;
                }
                WriteU32(output.AsSpan(off, 4), v0, bigEndian);
                WriteU32(output.AsSpan(off + 4, 4), v1, bigEndian);
            }
            plain = output;

            var padding = paddingOpt;
            if (padding == "pkcs7")
            {
                var pad = plain.Length > 0 ? plain[^1] : 0;
                var valid = pad >= 1 && pad <= 8 && pad <= plain.Length;
                if (valid)
                {
                    for (var i = plain.Length - pad; i < plain.Length; i++)
                        if (plain[i] != pad) { valid = false; break; }
                }
                if (!valid)
                    return EngineResult.Fail("PKCS#7 填充校验失败：密钥、算法（TEA/XTEA）、轮数、模式、字节序或 IV 很可能不正确（若原加密器不使用 PKCS#7，请把“填充”改为 none）");
                plain = plain[..^pad];
            }
            else if (padding == "zero")
            {
                var end = plain.Length;
                while (end > 0 && plain[end - 1] == 0) end--;
                plain = plain[..end];
            }
        }

        var score = FileSignatureInspector.Score(plain);
        var kind = FileSignatureInspector.Identify(plain);
        var message = kind != null
            ? $"解密完成（{alg.ToUpperInvariant()}）：输出文件头识别为 {kind}（签名置信度 {score:0.00}）"
            : score >= 0.5
                ? $"解密完成（{alg.ToUpperInvariant()}）：输出更像文本数据（置信度 {score:0.00}）"
                : $"已按 {alg.ToUpperInvariant()} 参数解密，但输出不是可识别的文件头，请核对密钥、算法与参数";
        return EngineResult.Ok(plain, message, Math.Max(0.35, score));
    }

    // ───────────────────────────── TEA / XTEA 块函数 ─────────────────────────────

    internal static void TeaEncryptBlock(ref uint v0, ref uint v1, uint[] k, int cycles)
    {
        unchecked
        {
            uint sum = 0;
            for (var i = 0; i < cycles; i++)
            {
                sum += Delta;
                v0 += ((v1 << 4) + k[0]) ^ (v1 + sum) ^ ((v1 >> 5) + k[1]);
                v1 += ((v0 << 4) + k[2]) ^ (v0 + sum) ^ ((v0 >> 5) + k[3]);
            }
        }
    }

    internal static void TeaDecryptBlock(ref uint v0, ref uint v1, uint[] k, int cycles)
    {
        unchecked
        {
            var sum = Delta * (uint)cycles;
            for (var i = 0; i < cycles; i++)
            {
                v1 -= ((v0 << 4) + k[2]) ^ (v0 + sum) ^ ((v0 >> 5) + k[3]);
                v0 -= ((v1 << 4) + k[0]) ^ (v1 + sum) ^ ((v1 >> 5) + k[1]);
                sum -= Delta;
            }
        }
    }

    internal static void XteaEncryptBlock(ref uint v0, ref uint v1, uint[] k, int cycles)
    {
        unchecked
        {
            uint sum = 0;
            for (var i = 0; i < cycles; i++)
            {
                v0 += (((v1 << 4) ^ (v1 >> 5)) + v1) ^ (sum + k[sum & 3]);
                sum += Delta;
                v1 += (((v0 << 4) ^ (v0 >> 5)) + v0) ^ (sum + k[(sum >> 11) & 3]);
            }
        }
    }

    internal static void XteaDecryptBlock(ref uint v0, ref uint v1, uint[] k, int cycles)
    {
        unchecked
        {
            var sum = Delta * (uint)cycles;
            for (var i = 0; i < cycles; i++)
            {
                v1 -= (((v0 << 4) ^ (v0 >> 5)) + v0) ^ (sum + k[(sum >> 11) & 3]);
                sum -= Delta;
                v0 -= (((v1 << 4) ^ (v1 >> 5)) + v1) ^ (sum + k[sum & 3]);
            }
        }
    }

    // ───────────────────────────── XXTEA ─────────────────────────────

    private static byte[]? XxteaDecryptBytes(byte[] data, uint[] k, bool bigEndian, out string error)
    {
        error = "";
        if (data.Length % 4 != 0) { error = $"XXTEA 密文长度（{data.Length}）不是 4 字节的倍数"; return null; }
        var n = data.Length / 4;
        if (n < 2) { error = "XXTEA 密文至少需要 8 字节"; return null; }

        var v = new uint[n];
        for (var i = 0; i < n; i++) v[i] = ReadU32(data.AsSpan(i * 4, 4), bigEndian);
        XxteaDecrypt(v, k);
        var output = new byte[data.Length];
        for (var i = 0; i < n; i++) WriteU32(output.AsSpan(i * 4, 4), v[i], bigEndian);
        return output;
    }

    internal static void XxteaEncrypt(uint[] v, uint[] k)
    {
        unchecked
        {
            var n = v.Length;
            var rounds = 6 + 52 / n;
            uint sum = 0;
            var z = v[n - 1];
            do
            {
                sum += Delta;
                var e = (sum >> 2) & 3;
                for (var p = 0; p < n - 1; p++)
                {
                    var y = v[p + 1];
                    var mx = (((z >> 5) ^ (y << 2)) + ((y >> 3) ^ (z << 4))) ^ ((sum ^ y) + (k[(p & 3) ^ e] ^ z));
                    z = v[p] += mx;
                }
                {
                    var y = v[0];
                    var mx = (((z >> 5) ^ (y << 2)) + ((y >> 3) ^ (z << 4))) ^ ((sum ^ y) + (k[((n - 1) & 3) ^ e] ^ z));
                    z = v[n - 1] += mx;
                }
            } while (--rounds != 0);
        }
    }

    internal static void XxteaDecrypt(uint[] v, uint[] k)
    {
        unchecked
        {
            var n = v.Length;
            var rounds = 6 + 52 / n;
            var sum = (uint)(rounds * (long)Delta);
            var y = v[0];
            do
            {
                var e = (sum >> 2) & 3;
                int p;
                for (p = n - 1; p > 0; p--)
                {
                    var z = v[p - 1];
                    var mx = (((z >> 5) ^ (y << 2)) + ((y >> 3) ^ (z << 4))) ^ ((sum ^ y) + (k[(p & 3) ^ e] ^ z));
                    y = v[p] -= mx;
                }
                {
                    var z = v[n - 1];
                    var mx = (((z >> 5) ^ (y << 2)) + ((y >> 3) ^ (z << 4))) ^ ((sum ^ y) + (k[e] ^ z));
                    y = v[0] -= mx;
                }
                sum -= Delta;
            } while (--rounds != 0);
        }
    }

    private static uint ReadU32(ReadOnlySpan<byte> s, bool bigEndian) => bigEndian
        ? (uint)((s[0] << 24) | (s[1] << 16) | (s[2] << 8) | s[3])
        : (uint)(s[0] | (s[1] << 8) | (s[2] << 16) | (s[3] << 24));

    private static void WriteU32(Span<byte> s, uint v, bool bigEndian)
    {
        if (bigEndian)
        {
            s[0] = (byte)(v >> 24); s[1] = (byte)(v >> 16); s[2] = (byte)(v >> 8); s[3] = (byte)v;
        }
        else
        {
            s[0] = (byte)v; s[1] = (byte)(v >> 8); s[2] = (byte)(v >> 16); s[3] = (byte)(v >> 24);
        }
    }
}