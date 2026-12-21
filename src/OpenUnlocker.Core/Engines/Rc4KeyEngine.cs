// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using System.Text;
using OpenUnlocker.Core.Models;
using OpenUnlocker.Core.Util;

namespace OpenUnlocker.Core.Engines;

/// <summary>
/// RC4 解密引擎（可配置丢字节数 drop，常见 0 / 768 / 3072）。
/// 许多早期勒索家族（以及部分现代家族的配置段）使用 RC4 或 RC4+固定前缀密钥。
/// </summary>
public sealed class Rc4KeyEngine : IFileDecryptEngine
{
    public string Id => "rc4-key";
    public string Name => "RC4 密钥解密";
    public string Category => "RC4";
    public bool NeedsKeyMaterial => true;

    public string Description =>
        "使用 RC4 流密码还原文件，支持原始密钥或 MD5/SHA1/SHA256/SHA384/SHA512/PBKDF2 派生密钥，并可跳过前 N 字节密钥流（drop=768 是 RC4-drop768）。" +
        "适用于 RC4 型加密器以及密钥已恢复的勒索文件。";

    public IReadOnlyList<EngineOption> Options { get; } = new[]
    {
        new EngineOption { Key = "keyDerivation", Label = "密钥派生", DefaultValue = "raw", Choices = CryptoPrimitives.Derivations },
        new EngineOption { Key = "drop", Label = "丢弃密钥流字节", DefaultValue = "0", Choices = new[] { "0", "256", "768", "3072" } },
    };

    public EngineResult Decrypt(byte[] data, EngineRequest request)
    {
        if (data.Length == 0) return EngineResult.Fail("输入文件为空");
        var material = request.Key is { Length: > 0 } ? request.Key : (!string.IsNullOrEmpty(request.Passphrase) ? Encoding.UTF8.GetBytes(request.Passphrase) : null);
        if (material == null) return EngineResult.Fail("需要提供 RC4 密钥材料");

        byte[] key;
        try
        {
            var derivation = request.GetOption("keyDerivation", "raw");
            var derivedLength = derivation.ToLowerInvariant() switch
            {
                "md5" => 16,
                "sha1" => 20,
                "sha256" => 32,
                "sha384" => 48,
                "sha512" => 64,
                "pbkdf2-sha1" or "pbkdf2-sha256" or "pbkdf2-sha512" => 32,
                _ => material.Length
            };
            key = CryptoPrimitives.DeriveKey(material, derivation, derivedLength);
        }
        catch (ArgumentException ex)
        {
            return EngineResult.Fail(ex.Message);
        }

        var drop = Math.Max(0, request.GetInt("drop", 0));
        var plain = Rc4Crypt(data, key, drop);
        var score = FileSignatureInspector.Score(plain);
        var kind = FileSignatureInspector.Identify(plain);
        var message = kind != null
            ? $"解密完成：输出文件头识别为 {kind}（签名置信度 {score:0.00}）"
            : "已按给定密钥执行 RC4 解密，但输出不是可识别的文件头，请核对密钥与 drop 参数";
        return EngineResult.Ok(plain, message, Math.Max(0.35, score));
    }

    internal static byte[] Rc4Crypt(byte[] data, byte[] key, int drop)
    {
        var s = new byte[256];
        for (var i = 0; i < 256; i++) s[i] = (byte)i;
        int j = 0;
        for (var i = 0; i < 256; i++)
        {
            j = (j + s[i] + key[i % key.Length]) & 0xFF;
            (s[i], s[j]) = (s[j], s[i]);
        }

        var a = 0;
        var b = 0;
        byte NextKeystreamByte()
        {
            a = (a + 1) & 0xFF;
            b = (b + s[a]) & 0xFF;
            (s[a], s[b]) = (s[b], s[a]);
            return s[(s[a] + s[b]) & 0xFF];
        }

        for (var i = 0; i < drop; i++) NextKeystreamByte();

        var output = new byte[data.Length];
        for (var i = 0; i < data.Length; i++) output[i] = (byte)(data[i] ^ NextKeystreamByte());
        return output;
    }
}