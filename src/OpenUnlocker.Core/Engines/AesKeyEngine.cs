// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using System.Security.Cryptography;
using System.Text;
using OpenUnlocker.Core.Models;
using OpenUnlocker.Core.Util;

namespace OpenUnlocker.Core.Engines;

/// <summary>
/// AES 文件解密引擎：支持 CBC / ECB / CFB-128 / CTR，密钥 128/192/256 位，
/// 多派生方式（raw/md5/sha*/PBKDF2），IV 可取全零、密文前缀、密文后缀或固定值。
/// 覆盖大量“AES + 密钥/口令”型加密器与已恢复会话密钥的勒索家族。
/// </summary>
public sealed class AesKeyEngine : IFileDecryptEngine
{
    public string Id => "aes-key";
    public string Name => "AES 密钥解密";
    public string Category => "AES";
    public bool NeedsKeyMaterial => true;

    public string Description =>
        "使用给定密钥/口令按 AES 还原文件。支持 CBC、ECB、CFB-128、CTR 四种模式；" +
        "密钥可由原始字节、MD5、SHA1/256/384/512 或 PBKDF2（SHA1/SHA256/SHA512）派生；IV 支持全零、密文前 16 字节、密文后 16 字节或固定 Hex。" +
        "提供 HiddenTear 等已知参数预设，一键套用常见家族的算法参数。" +
        "适用于拿到会话密钥（如从内存转储、RSA 解包得到）后的文件还原，也适用于口令型加密器。";

    public IReadOnlyList<EngineOption> Options { get; } = new[]
    {
        new EngineOption { Key = "preset", Label = "家族参数预设", DefaultValue = "custom", Choices = new[] { "custom", "hiddentear" },
            Help = "hiddentear：AES-128-CBC + 密钥=MD5(口令) + IV 全零 + PKCS#7（开源家族 HiddenTear 的公开实现参数）" },
        new EngineOption { Key = "mode", Label = "分组模式", DefaultValue = "CBC", Choices = new[] { "CBC", "ECB", "CFB", "CTR" } },
        new EngineOption { Key = "keyBits", Label = "密钥长度", DefaultValue = "256", Choices = new[] { "256", "128", "192" } },
        new EngineOption { Key = "keyDerivation", Label = "密钥派生", DefaultValue = "raw", Choices = CryptoPrimitives.Derivations, Help = "raw 表示把输入直接当作原始密钥" },
        new EngineOption { Key = "ivSource", Label = "IV 来源", DefaultValue = "zeros", Choices = new[] { "zeros", "prefix", "suffix", "fixed" } },
        new EngineOption { Key = "ivHex", Label = "固定 IV（32 位 Hex）", DefaultValue = "00000000000000000000000000000000" },
        new EngineOption { Key = "padding", Label = "填充", DefaultValue = "pkcs7", Choices = new[] { "pkcs7", "none", "zero" } },
        new EngineOption { Key = "saltHex", Label = "PBKDF2 盐（Hex / Base64，可空）", DefaultValue = "" },
        new EngineOption { Key = "saltFormat", Label = "盐格式", DefaultValue = "hex", Choices = new[] { "hex", "base64" } },
        new EngineOption { Key = "iterations", Label = "PBKDF2 迭代次数", DefaultValue = "1000" },
    };

    public EngineResult Decrypt(byte[] data, EngineRequest request)
    {
        if (data.Length == 0) return EngineResult.Fail("输入文件为空");

        // 家族预设会覆盖对应参数（用户选 custom 时完全按表单读取）
        var preset = request.GetOption("preset", "custom").ToLowerInvariant();
        string Opt(string key, string fallback) => preset switch
        {
            "hiddentear" => key switch
            {
                "mode" => "CBC",
                "keyBits" => "128",
                "keyDerivation" => "md5",
                "ivSource" => "zeros",
                "padding" => "pkcs7",
                _ => request.GetOption(key, fallback),
            },
            _ => request.GetOption(key, fallback),
        };
        if (preset is not ("custom" or "hiddentear"))
            return EngineResult.Fail("未知的家族预设：只能是 custom / hiddentear");

        var mode = Opt("mode", "CBC").ToUpperInvariant();
        var keyBits = int.TryParse(Opt("keyBits", "256"), out var kb) ? kb : 256;
        if (keyBits is not (128 or 192 or 256)) return EngineResult.Fail("密钥长度只能是 128 / 192 / 256 位");
        var keyLen = keyBits / 8;

        var material = ResolveMaterial(request, out var materialError);
        if (material == null) return EngineResult.Fail(materialError);

        byte[] key;
        try
        {
            var derivation = Opt("keyDerivation", "raw");
            if (derivation.Equals("raw", StringComparison.OrdinalIgnoreCase) && material.Length is 16 or 24 or 32)
            {
                // 原始密钥直接给出且长度恰为 128/192/256 位时，按实际长度使用，避免“恢复密钥长度与所选 keyBits 不一致”导致失败
                key = material;
            }
            else
            {
                key = CryptoPrimitives.DeriveKey(material, derivation, keyLen, ParseSalt(Opt("saltHex", ""), Opt("saltFormat", "hex")), request.GetInt("iterations", 1000));
            }
        }
        catch (ArgumentException ex)
        {
            return EngineResult.Fail(ex.Message);
        }

        // IV 与待解密主体
        var ivSource = Opt("ivSource", "zeros").ToLowerInvariant();
        if (ivSource is not ("zeros" or "prefix" or "suffix" or "fixed"))
            return EngineResult.Fail("IV 来源只能是 zeros / prefix / suffix / fixed");
        var paddingOpt = Opt("padding", "pkcs7").ToLowerInvariant();
        if (paddingOpt is not ("pkcs7" or "none" or "zero"))
            return EngineResult.Fail("填充只能是 pkcs7 / none / zero");
        byte[] iv;
        byte[] body;
        switch (ivSource)
        {
            case "prefix":
                if (data.Length <= 16) return EngineResult.Fail("密文长度不足 16 字节，无法把开头当作 IV");
                iv = data[..16];
                body = data[16..];
                break;
            case "suffix":
                if (data.Length <= 16) return EngineResult.Fail("密文长度不足 16 字节，无法把末尾当作 IV");
                iv = data[^16..];
                body = data[..^16];
                break;
            case "fixed":
                iv = Hex.Parse(Opt("ivHex", "00000000000000000000000000000000")) ?? new byte[16];
                if (iv.Length != 16) return EngineResult.Fail("固定 IV 必须是 16 字节（32 位 Hex）");
                body = data;
                break;
            default:
                iv = new byte[16];
                body = data;
                break;
        }

        byte[] plain;
        try
        {
            plain = mode switch
            {
                "ECB" => AesEcbDecrypt(body, key),
                "CBC" => AesCbcDecrypt(body, key, iv),
                "CFB" => AesCfb128Decrypt(body, key, iv),
                "CTR" => AesCtrCrypt(body, key, iv),
                _ => throw new ArgumentException("分组模式只能是 CBC / ECB / CFB / CTR")
            };
        }
        catch (ArgumentException ex)
        {
            return EngineResult.Fail(ex.Message);
        }
        catch (CryptographicException ex)
        {
            return EngineResult.Fail("AES 解密失败：" + ex.Message);
        }

        // 去填充
        var padding = paddingOpt;
        if (padding == "pkcs7" && mode is "CBC" or "ECB")
        {
            var pad = plain.Length > 0 ? plain[^1] : 0;
            var valid = pad >= 1 && pad <= 16 && pad <= plain.Length;
            if (valid)
            {
                for (var i = plain.Length - pad; i < plain.Length; i++)
                {
                    if (plain[i] != pad) { valid = false; break; }
                }
            }
            if (!valid)
                return EngineResult.Fail("PKCS#7 填充校验失败：密钥、模式、IV 或派生方式很可能不正确（若原加密器不使用 PKCS#7，请把“填充”改为 none）");
            plain = plain[..^pad];
        }
        else if (padding == "zero")
        {
            var end = plain.Length;
            while (end > 0 && plain[end - 1] == 0) end--;
            plain = plain[..end];
        }

        var score = FileSignatureInspector.Score(plain);
        var kind = FileSignatureInspector.Identify(plain);
        var message = kind != null
            ? $"解密完成：输出文件头识别为 {kind}（签名置信度 {score:0.00}）"
            : score >= 0.5
                ? $"解密完成：输出更像文本数据（置信度 {score:0.00}）"
                : "已按给定参数解密，但输出不是可识别的文件头，请人工核对密钥与参数";
        return EngineResult.Ok(plain, message, Math.Max(0.35, score));
    }

    private static byte[]? ParseSalt(string text, string format)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        if (format.Equals("base64", StringComparison.OrdinalIgnoreCase)) return Hex.FromBase64(text);
        return Hex.Parse(text) ?? Hex.FromBase64(text);
    }

    private static byte[]? ResolveMaterial(EngineRequest request, out string error)
    {
        error = "";
        if (request.Key is { Length: > 0 }) return request.Key;
        if (!string.IsNullOrEmpty(request.Passphrase)) return Encoding.UTF8.GetBytes(request.Passphrase);
        error = "需要提供密钥（Hex / Base64 / 文本）或口令";
        return null;
    }

    internal static byte[] AesEcbDecrypt(byte[] body, byte[] key)
    {
        if (body.Length == 0 || body.Length % 16 != 0)
            throw new ArgumentException($"ECB 密文长度（{body.Length}）不是 16 的倍数");
        using var aes = Aes.Create();
        aes.Key = key;
        return aes.DecryptEcb(body, PaddingMode.None);
    }

    internal static byte[] AesCbcDecrypt(byte[] body, byte[] key, byte[] iv)
    {
        if (body.Length == 0 || body.Length % 16 != 0)
            throw new ArgumentException($"CBC 密文长度（{body.Length}）不是 16 的倍数");
        using var aes = Aes.Create();
        aes.Key = key;
        return aes.DecryptCbc(body, iv, PaddingMode.None);
    }

    internal static byte[] AesCfb128Decrypt(byte[] body, byte[] key, byte[] iv)
    {
        using var aes = Aes.Create();
        aes.Key = key;
        aes.Mode = CipherMode.ECB;
        aes.Padding = PaddingMode.None;
        using var enc = aes.CreateEncryptor();
        var output = new byte[body.Length];
        var feedback = (byte[])iv.Clone();
        var keystream = new byte[16];
        for (var off = 0; off < body.Length; off += 16)
        {
            enc.TransformBlock(feedback, 0, 16, keystream, 0);
            var n = Math.Min(16, body.Length - off);
            for (var i = 0; i < n; i++) output[off + i] = (byte)(body[off + i] ^ keystream[i]);
            Array.Copy(body, off, feedback, 0, n);
        }
        enc.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
        return output;
    }

    internal static byte[] AesCtrCrypt(byte[] body, byte[] key, byte[] iv)
    {
        using var aes = Aes.Create();
        aes.Key = key;
        aes.Mode = CipherMode.ECB;
        aes.Padding = PaddingMode.None;
        using var enc = aes.CreateEncryptor();
        var output = new byte[body.Length];
        var counter = (byte[])iv.Clone();
        var keystream = new byte[16];
        for (var off = 0; off < body.Length; off += 16)
        {
            enc.TransformBlock(counter, 0, 16, keystream, 0);
            var n = Math.Min(16, body.Length - off);
            for (var i = 0; i < n; i++) output[off + i] = (byte)(body[off + i] ^ keystream[i]);
            ByteOps.IncrementBigEndian(counter);
        }
        enc.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
        return output;
    }
}