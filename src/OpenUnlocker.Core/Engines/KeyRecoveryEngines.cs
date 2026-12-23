// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using System.Security.Cryptography;
using System.Text;
using OpenUnlocker.Core.Models;
using OpenUnlocker.Core.Util;

namespace OpenUnlocker.Core.Engines;

/// <summary>
/// RSA 私钥解包：用 PEM 私钥解开“被 RSA 加密的会话密钥块”，得到对称密钥后交给文件型引擎。
/// 勒索软件通常用 RSA-OAEP/PKCS#1 包裹 AES 会话密钥；当私钥泄露、被查获或从内存中转储到时即可还原。
/// </summary>
public sealed class RsaKeyUnwrapEngine : IKeyRecoveryEngine
{
    public string Id => "rsa-unwrap";
    public string Name => "RSA 私钥解包会话密钥";
    public string Description =>
        "输入被 RSA 加密的会话密钥块（通常位于加密文件尾部/头部，或 PersonalID.txt 等文件中）以及对应的 PEM / DER 私钥，" +
        "按 PKCS#1 v1.5 或 OAEP（SHA-1/256/512）解出对称密钥，再配合 AES/RC4/ChaCha20 等引擎还原文件。" +
        "默认 auto 会依次尝试全部填充方案，无需事先知道勒索软件用的是哪一种。";

    public IReadOnlyList<EngineOption> Options { get; } = new[]
    {
        new EngineOption { Key = "padding", Label = "RSA 填充", DefaultValue = "auto", Choices = new[] { "auto", "pkcs1", "oaep-sha1", "oaep-sha256", "oaep-sha512" }, Help = "auto：依次尝试 pkcs1 → oaep-sha1 → oaep-sha256 → oaep-sha512" },
    };

    public EngineResult Recover(byte[] material, EngineRequest request)
    {
        if (material.Length == 0) return EngineResult.Fail("密钥块为空");
        if (string.IsNullOrWhiteSpace(request.PrivateKeyText))
            return EngineResult.Fail("需要提供 PEM 私钥（-----BEGIN PRIVATE KEY----- 或 -----BEGIN RSA PRIVATE KEY-----）");

        using var rsa = RSA.Create();
        try
        {
            var text = request.PrivateKeyText.Trim();
            if (text.Contains("-----BEGIN", StringComparison.Ordinal))
            {
                rsa.ImportFromPem(text);
            }
            else
            {
                var der = Hex.Parse(text);
                if (der == null)
                {
                    try { der = Convert.FromBase64String(text); } catch (FormatException) { der = null; }
                }
                if (der == null || der.Length == 0) return EngineResult.Fail("私钥既不是 PEM 文本，也不是合法的十六进制 / Base64 DER");
                try { rsa.ImportPkcs8PrivateKey(der, out _); }
                catch (CryptographicException) { rsa.ImportRSAPrivateKey(der, out _); }
            }
        }
        catch (Exception ex) when (ex is CryptographicException or ArgumentException)
        {
            return EngineResult.Fail("无法解析私钥：" + ex.Message);
        }

        var paddingName = request.GetOption("padding", "auto").ToLowerInvariant();
        var candidates = paddingName switch
        {
            "pkcs1" => new[] { ("pkcs1", RSAEncryptionPadding.Pkcs1) },
            "oaep-sha1" => new[] { ("oaep-sha1", RSAEncryptionPadding.OaepSHA1) },
            "oaep-sha256" => new[] { ("oaep-sha256", RSAEncryptionPadding.OaepSHA256) },
            "oaep-sha512" => new[] { ("oaep-sha512", RSAEncryptionPadding.OaepSHA512) },
            "auto" => new[]
            {
                ("pkcs1", RSAEncryptionPadding.Pkcs1), ("oaep-sha1", RSAEncryptionPadding.OaepSHA1),
                ("oaep-sha256", RSAEncryptionPadding.OaepSHA256), ("oaep-sha512", RSAEncryptionPadding.OaepSHA512),
            },
            _ => Array.Empty<(string, RSAEncryptionPadding)>(),
        };
        if (candidates.Length == 0) return EngineResult.Fail("RSA 填充只能是 auto / pkcs1 / oaep-sha1 / oaep-sha256 / oaep-sha512");

        foreach (var (name, padding) in candidates)
        {
            try
            {
                var key = rsa.Decrypt(material, padding);
                var how = paddingName == "auto" ? $"{name}，自动尝试" : name;
                return EngineResult.OkKey(key, $"RSA 解包成功（{how}，模数 {rsa.KeySize} 位），得到 {key.Length} 字节（{key.Length * 8} 位）会话密钥：{Hex.ToHex(key)}");
            }
            catch (CryptographicException)
            {
                // 尝试下一种填充
            }
        }
        return EngineResult.Fail($"RSA 解包失败：密文长度 {material.Length} 字节、填充 {paddingName} 与私钥（{rsa.KeySize} 位）不匹配，或私钥不对应");
    }
}

/// <summary>
/// 在内存转储 / 休眠文件中暴力定位 AES / RC4 密钥：
/// 滑动窗口取候选密钥，用“加密文件样本”验证——给定已知明文头部时做前缀比对，否则用强文件签名评分。
/// 对应 WanaKiwi 等工具的思路：勒索进程用过的会话密钥往往仍留在内存里。
/// </summary>
public sealed class KeySearchEngine : IKeyRecoveryEngine
{
    public string Id => "key-search";
    public string Name => "内存转储密钥搜索";
    public string Description =>
        "在内存转储（或 hiberfil.sys、pagefile.sys、进程 dump）中滑动扫描候选密钥，并用你提供的加密文件样本验证：" +
        "如果知道文件头部的已知明文则做精确前缀比对，否则用强文件签名（PDF/PNG/JPG/ZIP/DOCX 等）判断。" +
        "命中后把恢复出的密钥填入 AES/RC4 引擎即可批量解密。";

    public IReadOnlyList<EngineOption> Options { get; } = new[]
    {
        new EngineOption { Key = "keySizes", Label = "候选密钥长度（字节，逗号分隔）", DefaultValue = "32,16,24" },
        new EngineOption { Key = "step", Label = "滑动步长（字节）", DefaultValue = "16", Choices = new[] { "16", "8", "4", "1" } },
        new EngineOption { Key = "algorithms", Label = "尝试算法", DefaultValue = "aes", Choices = new[] { "aes", "aes,rc4", "rc4" } },
        new EngineOption { Key = "cipherLayout", Label = "样本密文布局", DefaultValue = "raw", Choices = new[] { "raw", "iv-prefix", "iv-suffix" },
            Help = "raw：样本首块可直接用 ECB 解密（ECB 或 IV 全零的 CBC）；iv-prefix：样本前 16 字节为 CBC 的 IV；iv-suffix：样本末尾 16 字节为 CBC 的 IV" },
        new EngineOption { Key = "startOffset", Label = "起始偏移（字节）", DefaultValue = "0" },
        new EngineOption { Key = "maxScanMb", Label = "最大扫描 MB（0 = 全部）", DefaultValue = "64" },
    };

    public EngineResult Recover(byte[] material, EngineRequest request)
    {
        if (material.Length < 16) return EngineResult.Fail("转储文件太小，无法扫描");
        var cipher = request.CipherSample;
        if (cipher == null || cipher.Length < 32)
            return EngineResult.Fail("需要提供加密文件样本（至少 32 字节，建议 64 字节以上）");
        var hint = request.KnownPlaintext is { Length: > 0 } ? request.KnownPlaintext : null;

        var layout = request.GetOption("cipherLayout", "raw").ToLowerInvariant();
        if (layout is not ("raw" or "iv-prefix" or "iv-suffix"))
            return EngineResult.Fail("样本密文布局只能是 raw / iv-prefix / iv-suffix");
        var ivPrefix = layout == "iv-prefix";
        var ivSuffix = layout == "iv-suffix";
        var iv = ivPrefix ? cipher.AsSpan(0, 16).ToArray() : ivSuffix ? cipher.AsSpan(cipher.Length - 16, 16).ToArray() : null;
        var body = ivPrefix ? cipher[16..] : ivSuffix ? cipher[..^16] : cipher;

        var keySizes = (request.GetOption("keySizes", "32,16,24"))
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => int.TryParse(s, out var v) ? v : 0)
            .Where(v => v is 16 or 24 or 32)
            .Distinct()
            .OrderByDescending(v => v)
            .ToArray();
        if (keySizes.Length == 0) return EngineResult.Fail("候选密钥长度只能是 16 / 24 / 32 的组合");

        var step = Math.Clamp(request.GetInt("step", 16), 1, 64);
        var algos = request.GetOption("algorithms", "aes").ToLowerInvariant();
        var useAes = algos.Contains("aes");
        var useRc4 = algos.Contains("rc4");
        if (!useAes && !useRc4)
            return EngineResult.Fail("尝试算法只能是 aes / aes,rc4 / rc4");
        var start = Math.Max(0, request.GetInt("startOffset", 0));
        var maxScan = request.GetInt("maxScanMb", 64);
        long limit = material.Length;
        if (maxScan > 0) limit = Math.Min(limit, start + (long)maxScan * 1024 * 1024);
        if (start >= limit) return EngineResult.Fail("起始偏移超出文件长度");

        var aesLen = body.Length / 16 * 16;
        if (aesLen < 16) useAes = false;
        var rc4Len = Math.Min(body.Length, 64);
        var hintLen = hint != null ? Math.Min(hint.Length, 64) : 0;
        if (hintLen is > 0 and < 4) hintLen = 0; // 太短的提示误报率过高

        var found = new List<(long Offset, int Size, string Algo, byte[] Key)>();
        using var aes = Aes.Create();
        aes.Mode = CipherMode.ECB;
        aes.Padding = PaddingMode.None;

        var blockIn = body.AsSpan(0, 16).ToArray();
        var blockOut = new byte[16];
        var sampleBuffer = new byte[aesLen];

        for (long off = start; off + 16 <= limit; off += step)
        {
            foreach (var ks in keySizes)
            {
                if (off + ks > material.Length) continue;
                var key = new byte[ks];
                Buffer.BlockCopy(material, (int)off, key, 0, ks);

                if (useAes && MatchesAes(aes, key, blockIn, blockOut, iv, hint, hintLen))
                {
                    // 命中后用整段样本再验证一次，排除极小概率误报
                    if (VerifyAes(aes, key, body.AsSpan(0, aesLen), sampleBuffer, iv, hint, hintLen))
                    {
                        found.Add((off, ks, "AES", key));
                        break;
                    }
                }

                if (useRc4 && MatchesRc4(key, body, rc4Len, hint, hintLen))
                {
                    found.Add((off, ks, "RC4", key));
                    break;
                }
            }
            if (found.Count >= 8) break;
        }

        if (found.Count == 0)
            return EngineResult.Fail($"在 {material.Length:N0} 字节的转储中（起始 {start:N0}，步长 {step}）未找到能通过校验的密钥。" +
                                     "建议：确认“样本密文布局”是否与加密方式一致（CBC 且 IV 在密文开头时选 iv-prefix）；" +
                                     "把步长改为 4 或 1 重试；提供加密文件的已知明文头部（如未加密同类文件的前 64 字节）可大幅提高命中率；" +
                                     "并尽量在勒索进程仍存活时抓取内存转储。");

        var best = found[0];
        var sb = new StringBuilder();
        sb.Append($"找到 {found.Count} 个候选密钥。最优：偏移 0x{best.Offset:X}，{best.Size * 8} 位 {best.Algo} 密钥 {Hex.ToHex(best.Key)}。");
        foreach (var f in found.Skip(1).Take(7))
            sb.Append($"\n另有：0x{f.Offset:X} {f.Size * 8} 位 {f.Algo} 密钥 {Hex.ToHex(f.Key)}");
        return EngineResult.OkKey(best.Key, sb.ToString());
    }

    private static bool MatchesAes(Aes aes, byte[] key, byte[] blockIn, byte[] blockOut, byte[]? iv, byte[]? hint, int hintLen)
    {
        try
        {
            aes.Key = key;
            aes.DecryptEcb(blockIn, blockOut, PaddingMode.None);
        }
        catch (CryptographicException)
        {
            return false;
        }

        if (iv != null)
            for (var i = 0; i < 16; i++) blockOut[i] ^= iv[i];

        if (hint != null && hintLen > 0)
        {
            var n = Math.Min(16, hintLen);
            return blockOut.AsSpan(0, n).SequenceEqual(hint.AsSpan(0, n));
        }
        return FileSignatureInspector.StrongScore(blockOut) >= 0.8;
    }

    private static bool VerifyAes(Aes aes, byte[] key, ReadOnlySpan<byte> body, byte[] buffer, byte[]? iv, byte[]? hint, int hintLen)
    {
        try
        {
            aes.Key = key;
            aes.DecryptEcb(body, buffer, PaddingMode.None);
        }
        catch (CryptographicException)
        {
            return false;
        }

        if (iv != null)
        {
            // CBC 解密链：P[i] = D(C[i]) XOR C[i-1]（C[-1] = IV）
            var previous = iv;
            var chain = new byte[buffer.Length];
            Buffer.BlockCopy(buffer, 0, chain, 0, buffer.Length);
            for (var block = 0; block < buffer.Length / 16; block++)
            {
                var off = block * 16;
                for (var i = 0; i < 16; i++) buffer[off + i] = (byte)(chain[off + i] ^ previous[i]);
                previous = body.Slice(off, 16).ToArray();
            }
        }

        if (hint != null && hintLen > 0)
        {
            // 提示可能比样本主体更长（例如 48 字节样本 + 64 字节提示），只比较实际解出的部分
            var n = Math.Min(hintLen, buffer.Length);
            return buffer.AsSpan(0, n).SequenceEqual(hint.AsSpan(0, n));
        }
        return FileSignatureInspector.StrongScore(buffer) >= 0.8;
    }

    private static bool MatchesRc4(byte[] key, byte[] body, int length, byte[]? hint, int hintLen)
    {
        Span<byte> s = stackalloc byte[256];
        for (var i = 0; i < 256; i++) s[i] = (byte)i;
        var j = 0;
        for (var i = 0; i < 256; i++)
        {
            j = (j + s[i] + key[i % key.Length]) & 0xFF;
            (s[i], s[j]) = (s[j], s[i]);
        }

        var n = Math.Min(length, 64);
        Span<byte> plain = stackalloc byte[64];
        int a = 0, b = 0;
        for (var i = 0; i < n; i++)
        {
            a = (a + 1) & 0xFF;
            b = (b + s[a]) & 0xFF;
            (s[a], s[b]) = (s[b], s[a]);
            plain[i] = (byte)(body[i] ^ s[(s[a] + s[b]) & 0xFF]);
        }

        if (hint != null && hintLen > 0)
        {
            var cmp = Math.Min(hintLen, n);
            return plain[..cmp].SequenceEqual(hint.AsSpan(0, cmp));
        }
        return FileSignatureInspector.StrongScore(plain[..n]) >= 0.8;
    }
}

/// <summary>从内存转储或任意二进制文件中提取 PEM 私钥块，便于继续用 rsa-unwrap 解包。</summary>
public sealed class PemExtractEngine : IKeyRecoveryEngine
{
    public string Id => "pem-extract";
    public string Name => "从转储中提取 PEM 私钥";
    public string Description =>
        "在内存转储或文本中搜索 -----BEGIN … PRIVATE KEY----- 块并原样输出，可复制到“RSA 私钥解包”中使用。";

    public IReadOnlyList<EngineOption> Options { get; } = Array.Empty<EngineOption>();

    public EngineResult Recover(byte[] material, EngineRequest request)
    {
        const string begin = "-----BEGIN ";
        var text = Encoding.ASCII.GetString(material);
        var search = 0;
        var keys = new List<string>();
        while (true)
        {
            var b = text.IndexOf(begin, search, StringComparison.Ordinal);
            if (b < 0) break;
            var headerEnd = text.IndexOf("-----", b + begin.Length, StringComparison.Ordinal);
            if (headerEnd < 0) break;
            var header = text.Substring(b, headerEnd + 5 - b);
            if (!header.Contains("PRIVATE KEY")) { search = headerEnd + 5; continue; }
            var footer = "-----END " + header.Substring(begin.Length);
            var e = text.IndexOf(footer, headerEnd + 5, StringComparison.Ordinal);
            if (e < 0) { search = headerEnd + 5; continue; }
            var pem = text.Substring(b, e + footer.Length - b);
            keys.Add(pem);
            search = e + footer.Length;
            if (keys.Count >= 8) break;
        }

        if (keys.Count == 0) return EngineResult.Fail("未找到 PEM 私钥块（-----BEGIN … PRIVATE KEY-----）");
        var bytes = Encoding.UTF8.GetBytes(keys[0]);
        return EngineResult.OkKey(bytes, $"找到 {keys.Count} 个私钥块，已输出第一个（{keys[0].Split('\n')[0].Trim()}）。可粘贴到 RSA 解包引擎的私钥框。", keys[0]);
    }
}

/// <summary>所有内置引擎的目录。</summary>
public static class EngineCatalog
{
    private static readonly IFileDecryptEngine[] FileEnginesArray =
    {
        new XorBruteForceEngine(),
        new KeystreamRecoveryEngine(),
        new XorKeyedEngine(),
        new AesKeyEngine(),
        new Rc4KeyEngine(),
        new StreamCipherEngine(),
        new XteaEngine(),
    };

    private static readonly IKeyRecoveryEngine[] KeyEnginesArray =
    {
        new KeySearchEngine(),
        new RsaKeyUnwrapEngine(),
        new PemExtractEngine(),
    };

    public static IReadOnlyList<IFileDecryptEngine> FileEngines => FileEnginesArray;
    public static IReadOnlyList<IKeyRecoveryEngine> KeyEngines => KeyEnginesArray;

    public static IFileDecryptEngine? FindFileEngine(string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        // 兼容旧 ID：v1.0.2 及以前短密钥暴力破解引擎叫 xor-bruteforce
        if (string.Equals(id, XorBruteForceEngine.LegacyEngineId, StringComparison.OrdinalIgnoreCase)) id = XorBruteForceEngine.EngineId;
        return FileEnginesArray.FirstOrDefault(e => string.Equals(e.Id, id, StringComparison.OrdinalIgnoreCase));
    }

    public static IKeyRecoveryEngine? FindKeyEngine(string? id) =>
        string.IsNullOrEmpty(id) ? null : KeyEnginesArray.FirstOrDefault(e => string.Equals(e.Id, id, StringComparison.OrdinalIgnoreCase));
}