// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using OpenUnlocker.Core.Models;
using OpenUnlocker.Core.Util;

namespace OpenUnlocker.Core.Engines;

/// <summary>
/// XOR 暴力破解：枚举 1 字节（256 种）或 2 字节（65536 种）密钥，用文件头魔数与可打印文本比例打分。
/// 针对 Xorist 系“单字节/双字节循环 XOR”以及大量简单 XOR 锁文件器。
/// </summary>
public sealed class XorBruteForceEngine : IFileDecryptEngine
{
    public string Id => "xor-bruteforce";
    public string Name => "XOR 暴力破解（1–2 字节密钥）";
    public string Category => "XOR";
    public bool NeedsKeyMaterial => false;

    public string Description =>
        "无需密钥：枚举 1 字节（256 种）或 2 字节（65536 种）循环 XOR 密钥，对每个候选解密文件头并用文件签名/文本比例打分，取最优候选。" +
        "适用于使用固定短密钥的 XOR 型勒索软件（Xorist 多数变体、Nemucod 及大量自制锁文件器）。";

    public IReadOnlyList<EngineOption> Options { get; } = new[]
    {
        new EngineOption { Key = "maxKeyLength", Label = "最大密钥长度", DefaultValue = "1", Choices = new[] { "1", "2" } },
        new EngineOption { Key = "minScore", Label = "最低置信阈值 (0–1)", DefaultValue = "0.6" },
    };

    public EngineResult Decrypt(byte[] data, EngineRequest request)
    {
        if (data.Length == 0) return EngineResult.Fail("输入文件为空");

        var maxLen = Math.Clamp(request.GetInt("maxKeyLength", 1), 1, 2);
        var minScore = 0.6;
        _ = double.TryParse(request.GetOption("minScore", "0.6"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out minScore);

        var sampleLen = Math.Min(data.Length, 512);
        var sample = data.AsSpan(0, sampleLen).ToArray();

        double bestScore = -1;
        byte[]? bestKey = null;
        byte[]? bestPlain = null;

        // 1 字节
        for (var k = 0; k < 256; k++)
        {
            var key = new[] { (byte)k };
            var plain = CryptoPrimitives.ApplyKeystream(sample, key, "xor", true);
            var score = FileSignatureInspector.Score(plain);
            if (score > bestScore) { bestScore = score; bestKey = key; bestPlain = plain; }
            if (bestScore >= 0.985) break;
        }

        // 2 字节
        if (maxLen >= 2 && bestScore < 0.985)
        {
            var key = new byte[2];
            for (var k = 0; k < 65536; k++)
            {
                key[0] = (byte)(k & 0xFF);
                key[1] = (byte)(k >> 8);
                var plain = CryptoPrimitives.ApplyKeystream(sample, key, "xor", true);
                var score = FileSignatureInspector.Score(plain);
                if (score > bestScore) { bestScore = score; bestKey = key; bestPlain = plain; }
                if (bestScore >= 0.985) break;
            }
        }

        if (bestKey == null || bestPlain == null || bestScore < minScore)
        {
            return EngineResult.Fail($"未找到可信的 XOR 密钥（最佳候选 {Hex.ToHex(bestKey ?? Array.Empty<byte>())}，得分 {Math.Max(0, bestScore):0.00} < 阈值 {minScore:0.00}）。" +
                                     "如果密钥超过 2 字节，请改用“已知明文密钥流恢复”或“XOR 已知密钥解密”。");
        }

        var full = CryptoPrimitives.ApplyKeystream(data, bestKey, "xor", true);
        var kind = FileSignatureInspector.Identify(full);
        var keyHex = Hex.ToHex(bestKey);
        var message = bestKey.All(b => b == 0)
            ? "最优密钥是 0x00（即输入本身看起来就是正常文件，可能未被加密）"
            : $"找到 XOR 密钥 0x{keyHex}（{bestKey.Length} 字节），文件头识别为 {kind ?? "未知类型"}，置信度 {bestScore:0.00}";
        return EngineResult.Ok(full, message, Math.Max(0.4, bestScore));
    }
}

/// <summary>
/// 已知明文密钥流恢复：给出同一文件加密前（明文）与加密后（密文）的头部字节，恢复出密钥流，
/// 再作用到其他文件上。XOR、ADD、SUB 三类流变换均适用；
/// 对“密钥流重用”的流密码（RC4/ChaCha20/AES-CTR 使用同一 nonce）同样有效，因为此时 keystream = 明文 XOR 密文。
/// </summary>
public sealed class KeystreamRecoveryEngine : IFileDecryptEngine
{
    public string Id => "keystream-recovery";
    public string Name => "已知明文密钥流恢复";
    public string Category => "Keystream";
    public bool NeedsKeyMaterial => false;

    public string Description =>
        "已知明文攻击：如果有一个文件的原始版本和它的加密版本（例如同一个 PDF 的备份与加密件），取两者头部至少 16–256 字节，" +
        "即可恢复密钥流并解密同一密钥下的其他文件。支持 XOR / ADD / SUB 三种变换；对 RC4、ChaCha20、AES-CTR 等流密码的 nonce 重用时同样适用。" +
        "对 Xorist（密钥周期短于样本长度）请保持“周期复用密钥”为 true。";

    public IReadOnlyList<EngineOption> Options { get; } = new[]
    {
        new EngineOption { Key = "mode", Label = "变换模式", DefaultValue = "xor", Choices = new[] { "xor", "add", "sub" } },
        new EngineOption { Key = "repeat", Label = "周期复用密钥流", DefaultValue = "true", Choices = new[] { "true", "false" }, Help = "已知明文长度 ≥ 一个完整密钥周期时才有意义" },
    };

    public EngineResult Decrypt(byte[] data, EngineRequest request)
    {
        if (data.Length == 0) return EngineResult.Fail("输入文件为空");
        var p = request.KnownPlaintext;
        var c = request.KnownCiphertext;
        if (p == null || c == null || p.Length == 0 || c.Length == 0)
            return EngineResult.Fail("需要同时提供“已知明文样本”和“对应的密文样本”（同一文件加密前后的头部至少 16 字节）");

        var len = Math.Min(p.Length, c.Length);
        if (len < 16) return EngineResult.Fail($"样本太短（{len} 字节），至少需要 16 字节");

        var mode = request.GetOption("mode", "xor").ToLowerInvariant();
        var keystream = new byte[len];
        switch (mode)
        {
            case "xor":
                for (var i = 0; i < len; i++) keystream[i] = (byte)(p[i] ^ c[i]);
                break;
            case "add": // c = p + k
                for (var i = 0; i < len; i++) keystream[i] = (byte)(c[i] - p[i]);
                break;
            case "sub": // c = p - k
                for (var i = 0; i < len; i++) keystream[i] = (byte)(p[i] - c[i]);
                break;
            default:
                return EngineResult.Fail("变换模式只能是 xor / add / sub");
        }

        var repeat = request.GetBool("repeat", true);
        var plain = CryptoPrimitives.ApplyKeystream(data, keystream, mode, repeat);
        var score = FileSignatureInspector.Score(plain);
        var kind = FileSignatureInspector.Identify(plain);
        var coverage = repeat ? "整文件" : $"仅前 {len} 字节";
        var message = $"已从 {len} 字节样本恢复密钥流（{mode}，{(repeat ? "周期复用" : "不复用")}，覆盖{coverage}）；" +
                      (kind != null ? $"输出文件头识别为 {kind}（置信度 {score:0.00}）" : "输出未识别为常见文件头，请检查样本是否取自同一密钥下的加密文件");
        return EngineResult.Ok(plain, message, Math.Max(0.35, score));
    }
}