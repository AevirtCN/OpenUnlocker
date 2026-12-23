// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using System.Runtime.CompilerServices;
using OpenUnlocker.Core.Models;
using OpenUnlocker.Core.Util;

namespace OpenUnlocker.Core.Engines;

/// <summary>
/// 短密钥暴力破解：枚举 1–3 字节（256 / 65,536 / 16,777,216 种）周期密钥，
/// 支持 XOR、ADD（密文=明文+密钥）、SUB（密文=明文-密钥）三种变换以及自动识别模式。
/// 先对前 8 字节做“像不像文件头”的高速预筛，只对通过预筛的候选做完整签名/文本评分。
/// 针对 Xorist 系及其加法/减法变体、Nemucod 以及大量自制短密钥锁文件器。
/// </summary>
public sealed class XorBruteForceEngine : IFileDecryptEngine
{
    public const string EngineId = "shortkey-bruteforce";
    public const string LegacyEngineId = "xor-bruteforce";

    public string Id => EngineId;
    public string Name => "短密钥暴力破解（XOR / ADD / SUB，1–3 字节）";
    public string Category => "XOR";
    public bool NeedsKeyMaterial => false;

    public string Description =>
        "无需密钥：枚举 1 字节（256 种）、2 字节（65,536 种）或 3 字节（约 1677 万种）循环密钥，" +
        "支持 XOR、ADD（密文=明文+密钥）、SUB（密文=明文-密钥），并可自动识别变换模式。" +
        "对每个候选解密文件头并用文件签名/文本比例打分，取最优候选；3 字节模式会并行枚举并做前缀预筛。" +
        "适用于 Xorist 多数变体及其加减变体、Nemucod 及大量固定短密钥的自制锁文件器。";

    public IReadOnlyList<EngineOption> Options { get; } = new[]
    {
        new EngineOption { Key = "mode", Label = "变换模式", DefaultValue = "auto", Choices = new[] { "auto", "xor", "add", "sub" }, Help = "auto：依次尝试 xor / add / sub 并取最优" },
        new EngineOption { Key = "maxKeyLength", Label = "最大密钥长度", DefaultValue = "2", Choices = new[] { "1", "2", "3" }, Help = "3 字节约 1677 万种候选，单文件通常 0.5–3 秒" },
        new EngineOption { Key = "minScore", Label = "最低置信阈值 (0–1)", DefaultValue = "0.6" },
    };

    private static readonly string[] ModeNames = { "xor", "add", "sub" };
    // 命中强签名（≥0.985）即可停止继续扩大密钥长度 / 尝试其他模式；纯文本最高 0.96，不会触发提前停止
    private const double StrongHitScore = 0.985;

    public EngineResult Decrypt(byte[] data, EngineRequest request)
    {
        if (data.Length == 0) return EngineResult.Fail("输入文件为空");

        var maxLen = Math.Clamp(request.GetInt("maxKeyLength", 2), 1, 3);
        var modeOpt = request.GetOption("mode", "auto").ToLowerInvariant();
        int[] modes;
        bool auto;
        switch (modeOpt)
        {
            case "auto": modes = new[] { 0, 1, 2 }; auto = true; break;
            case "xor": modes = new[] { 0 }; auto = false; break;
            case "add": modes = new[] { 1 }; auto = false; break;
            case "sub": modes = new[] { 2 }; auto = false; break;
            default: return EngineResult.Fail("变换模式只能是 auto / xor / add / sub");
        }
        var minScore = 0.6;
        if (!double.TryParse(request.GetOption("minScore", "0.6"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var parsedMin))
            return EngineResult.Fail("最低置信阈值 minScore 必须是 0–1 之间的小数");
        if (double.IsNaN(parsedMin) || parsedMin < 0 || parsedMin > 1)
            return EngineResult.Fail("最低置信阈值 minScore 必须在 0–1 之间");
        minScore = parsedMin;

        var sample = data.AsSpan(0, Math.Min(data.Length, 512)).ToArray();

        double bestScore = -1;
        byte[]? bestKey = null;
        int bestMode = modes[0];

        for (var mi = 0; mi < modes.Length; mi++)
        {
            var mode = modes[mi];
            for (var keyLen = 1; keyLen <= maxLen; keyLen++)
            {
                if (SearchLength(sample, keyLen, mode, out var score, out var key))
                {
                    if (score > bestScore) { bestScore = score; bestKey = key; bestMode = mode; }
                    if (bestScore >= StrongHitScore) break; // 已命中强签名/纯文本，无需再扩大密钥长度或尝试其他模式
                }
            }
            if (bestScore >= StrongHitScore) break;
        }

        if (bestKey == null || bestScore < minScore)
        {
            return EngineResult.Fail($"未找到可信的短密钥（最佳候选 {(bestKey != null ? "0x" + Hex.ToHex(bestKey) : "无")}，得分 {Math.Max(0, bestScore):0.00} < 阈值 {minScore:0.00}；" +
                                     $"已尝试模式 {(auto ? "xor/add/sub" : ModeNames[bestMode])}、最长 {maxLen} 字节）。" +
                                     "如果密钥超过 3 字节，请改用“已知明文密钥流恢复”或“XOR 已知密钥解密”；也可以提高最大密钥长度或降低阈值后重试。");
        }

        var modeName = ModeNames[bestMode];
        var full = CryptoPrimitives.ApplyKeystream(data, bestKey, modeName, true);
        var kind = FileSignatureInspector.Identify(full);
        var keyHex = Hex.ToHex(bestKey);
        var modeText = auto ? $"{modeName}，自动识别" : modeName;
        var message = bestKey.All(b => b == 0)
            ? $"最优密钥是 0x00（模式 {modeText}；输入本身看起来就是正常文件，可能未被加密）"
            : $"找到 {modeName.ToUpperInvariant()} 密钥 0x{keyHex}（{bestKey.Length} 字节，模式 {modeText}），文件头识别为 {kind ?? "未知类型"}，置信度 {bestScore:0.00}";
        return EngineResult.Ok(full, message, Math.Max(0.4, bestScore));
    }

    /// <summary>枚举指定长度的全部候选密钥，返回该长度下的最佳得分（无通过预筛的候选则返回 false）。</summary>
    private static bool SearchLength(byte[] sample, int keyLen, int mode, out double score, out byte[]? key)
    {
        score = -1;
        key = null;
        var canPrefilter = sample.Length >= 8;
        var modeName = ModeNames[mode];
        ReadOnlySpan<byte> c = sample;

        bool TryCandidate(byte[] cand, ref double best, ref byte[]? bestKey)
        {
            var plain = CryptoPrimitives.ApplyKeystream(sample, cand, modeName, true);
            var sc = FileSignatureInspector.Score(plain);
            if (sc > best) { best = sc; bestKey = cand; }
            return sc >= StrongHitScore;
        }

        if (keyLen == 1)
        {
            for (var k = 0; k < 256; k++)
            {
                var kk = (byte)k;
                if (canPrefilter && !PrefixPasses(c, 1, kk, kk, kk, mode)) continue;
                if (TryCandidate(new[] { kk }, ref score, ref key)) break;
            }
        }
        else if (keyLen == 2)
        {
            for (var k = 0; k < 65536; k++)
            {
                var k0 = (byte)(k & 0xFF);
                var k1 = (byte)(k >> 8);
                if (canPrefilter && !PrefixPasses(c, 2, k0, k1, k0, mode)) continue;
                if (TryCandidate(new[] { k0, k1 }, ref score, ref key)) break;
            }
        }
        else
        {
            // 3 字节：并行枚举 256×256×256，命中强签名或完整文本后立即停止
            double bestScore = -1;
            byte[]? bestKey = null;
            var stop = 0;
            var gate = new object();
            Parallel.For(0, 256, (k0i, state) =>
            {
                if (Volatile.Read(ref stop) != 0) { state.Stop(); return; }
                var k0 = (byte)k0i;
                double localBest = -1;
                byte[]? localKey = null;
                for (var k1 = 0; k1 < 256 && Volatile.Read(ref stop) == 0; k1++)
                {
                    for (var k2 = 0; k2 < 256; k2++)
                    {
                        if (canPrefilter && !PrefixPasses(sample, 3, k0, (byte)k1, (byte)k2, mode)) continue;
                        var cand = new[] { k0, (byte)k1, (byte)k2 };
                        var plain = CryptoPrimitives.ApplyKeystream(sample, cand, modeName, true);
                        var sc = FileSignatureInspector.Score(plain);
                        if (sc > localBest)
                        {
                            localBest = sc;
                            localKey = cand;
                            if (sc >= StrongHitScore)
                            {
                                Volatile.Write(ref stop, 1);
                                break;
                            }
                        }
                    }
                }
                if (localBest > 0)
                {
                    lock (gate)
                    {
                        if (localBest > bestScore) { bestScore = localBest; bestKey = localKey; }
                    }
                }
            });
            score = bestScore;
            key = bestKey;
        }
        return key != null && score > 0;
    }

    /// <summary>热路径预筛：按候选密钥还原前 8 字节，判断是否可能为文件头 / 文本开头。</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool PrefixPasses(ReadOnlySpan<byte> c, int keyLen, byte k0, byte k1, byte k2, int mode)
    {
        Span<byte> p = stackalloc byte[8];
        if (keyLen == 3)
        {
            p[0] = Transform(c[0], k0, mode); p[1] = Transform(c[1], k1, mode); p[2] = Transform(c[2], k2, mode);
            p[3] = Transform(c[3], k0, mode); p[4] = Transform(c[4], k1, mode); p[5] = Transform(c[5], k2, mode);
            p[6] = Transform(c[6], k0, mode); p[7] = Transform(c[7], k1, mode);
        }
        else if (keyLen == 2)
        {
            p[0] = Transform(c[0], k0, mode); p[1] = Transform(c[1], k1, mode);
            p[2] = Transform(c[2], k0, mode); p[3] = Transform(c[3], k1, mode);
            p[4] = Transform(c[4], k0, mode); p[5] = Transform(c[5], k1, mode);
            p[6] = Transform(c[6], k0, mode); p[7] = Transform(c[7], k1, mode);
        }
        else
        {
            for (var i = 0; i < 8; i++) p[i] = Transform(c[i], k0, mode);
        }
        return FileSignatureInspector.LooksPlausiblePrefix(p);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte Transform(byte c, byte k, int mode) => mode switch
    {
        0 => (byte)(c ^ k),   // xor
        1 => (byte)(c - k),   // 解密 ADD：c = p + k  =>  p = c - k
        _ => (byte)(c + k),   // 解密 SUB：c = p - k  =>  p = c + k
    };
}

/// <summary>
/// 已知明文密钥流恢复：给出同一文件加密前（明文）与加密后（密文）的头部字节，恢复出密钥流，
/// 再作用到其他文件上。XOR、ADD、SUB 三类流变换均适用（可自动识别）；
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
        "即可恢复密钥流并解密同一密钥下的其他文件。支持 XOR / ADD / SUB 三种变换，并可设为 auto 自动识别；" +
        "对 RC4、ChaCha20、AES-CTR 等流密码的 nonce 重用时同样适用。" +
        "对 Xorist（密钥周期短于样本长度）请保持“周期复用密钥流”为 true。";

    public IReadOnlyList<EngineOption> Options { get; } = new[]
    {
        new EngineOption { Key = "mode", Label = "变换模式", DefaultValue = "xor", Choices = new[] { "xor", "add", "sub", "auto" }, Help = "auto：三种变换都试一遍，按输出文件头评分取最优" },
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

        var modeOpt = request.GetOption("mode", "xor").ToLowerInvariant();
        string[] modes;
        bool auto;
        switch (modeOpt)
        {
            case "auto": modes = new[] { "xor", "add", "sub" }; auto = true; break;
            case "xor": case "add": case "sub": modes = new[] { modeOpt }; auto = false; break;
            default: return EngineResult.Fail("变换模式只能是 xor / add / sub / auto");
        }

        var repeat = request.GetBool("repeat", true);
        double bestScore = -1;
        string bestMode = modes[0];
        byte[]? bestPlain = null;

        foreach (var mode in modes)
        {
            // 由明文 / 密文样本反推密钥流：xor: p^c；add（c=p+k）: c-p；sub（c=p-k）: p-c
            var keystream = new byte[len];
            switch (mode)
            {
                case "xor": for (var i = 0; i < len; i++) keystream[i] = (byte)(p[i] ^ c[i]); break;
                case "add": for (var i = 0; i < len; i++) keystream[i] = (byte)(c[i] - p[i]); break;
                default: for (var i = 0; i < len; i++) keystream[i] = (byte)(p[i] - c[i]); break;
            }
            var plain = CryptoPrimitives.ApplyKeystream(data, keystream, mode, repeat);
            var sc = FileSignatureInspector.Score(plain);
            if (sc > bestScore) { bestScore = sc; bestMode = mode; bestPlain = plain; }
            if (sc >= 0.985) break;
        }

        var finalPlain = bestPlain!;
        var kind = FileSignatureInspector.Identify(finalPlain);
        var coverage = repeat ? "整文件" : $"仅前 {len} 字节";
        var modeText = auto ? $"{bestMode}，自动识别" : bestMode;
        var message = $"已从 {len} 字节样本恢复密钥流（{modeText}，{(repeat ? "周期复用" : "不复用")}，覆盖{coverage}）；" +
                      (kind != null ? $"输出文件头识别为 {kind}（置信度 {Math.Max(0, bestScore):0.00}）" : "输出未识别为常见文件头，请检查样本是否取自同一密钥下的加密文件");
        return EngineResult.Ok(finalPlain, message, Math.Max(0.35, bestScore));
    }
}