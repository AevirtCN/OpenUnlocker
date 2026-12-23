// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using System.Text;
using OpenUnlocker.Core.Models;
using OpenUnlocker.Core.Util;

namespace OpenUnlocker.Core.Engines;

/// <summary>已知密钥的 XOR / ADD / SUB 周期密钥流解密（如 Xorist 家族的固定 4 字节密钥）。</summary>
public sealed class XorKeyedEngine : IFileDecryptEngine
{
    public string Id => "xor-keyed";
    public string Name => "XOR / ADD 已知密钥解密";
    public string Category => "XOR";
    public bool NeedsKeyMaterial => true;

    public string Description =>
        "用给定密钥对文件做周期性的 XOR / ADD / SUB 变换。Xorist、Nemucod 等家族以及大量“简单加密器”使用单字节到数十字节的固定密钥；" +
        "当密钥来自注册表、样本分析或勒索信时可在此直接输入。";

    public IReadOnlyList<EngineOption> Options { get; } = new[]
    {
        new EngineOption { Key = "mode", Label = "变换模式", DefaultValue = "xor", Choices = new[] { "xor", "add", "sub" }, Help = "add：密文=明文+密钥；sub：密文=明文-密钥" },
        new EngineOption { Key = "keyFormat", Label = "密钥格式", DefaultValue = "hex", Choices = new[] { "hex", "utf8", "base64" } },
        new EngineOption { Key = "repeat", Label = "周期复用密钥", DefaultValue = "true", Choices = new[] { "true", "false" } },
    };

    public EngineResult Decrypt(byte[] data, EngineRequest request)
    {
        if (data.Length == 0) return EngineResult.Fail("输入文件为空");

        var error = "";
        byte[]? key;
        if (request.Key is { Length: > 0 }) key = request.Key;
        else key = ParseText(request.Passphrase, request.GetOption("keyFormat", "hex"), out error);
        if (key == null) return EngineResult.Fail(error);

        var mode = request.GetOption("mode", "xor").ToLowerInvariant();
        if (mode is not ("xor" or "add" or "sub"))
            return EngineResult.Fail("变换模式只能是 xor / add / sub");
        var repeat = request.GetBool("repeat", true);
        var plain = CryptoPrimitives.ApplyKeystream(data, key, mode, repeat);

        var score = FileSignatureInspector.Score(plain);
        var kind = FileSignatureInspector.Identify(plain);
        var message = kind != null
            ? $"解密完成：输出文件头识别为 {kind}（签名置信度 {score:0.00}）"
            : "已按给定密钥执行变换，但输出不是可识别的文件头，请核对密钥、模式与是否周期复用";
        return EngineResult.Ok(plain, message, Math.Max(0.35, score));
    }

    internal static byte[]? ParseText(string? text, string format, out string error)
    {
        error = "";
        if (string.IsNullOrEmpty(text)) { error = "需要提供密钥（非空）"; return null; }
        switch (format.ToLowerInvariant())
        {
            case "utf8":
            case "text":
                return Encoding.UTF8.GetBytes(text);
            case "base64":
                var b = Hex.FromBase64(text);
                if (b == null || b.Length == 0) error = "密钥不是合法的 Base64";
                return b;
            default:
                var h = Hex.Parse(text);
                if (h == null || h.Length == 0) error = "密钥不是合法的十六进制（可带空格 / 0x 前缀 / 连字符）";
                return h;
        }
    }
}