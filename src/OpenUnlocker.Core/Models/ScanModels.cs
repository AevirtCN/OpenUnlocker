// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

namespace OpenUnlocker.Core.Models;

/// <summary>扫描到的一个可疑文件。</summary>
public sealed class ScanFinding
{
    public string FullPath { get; init; } = "";
    public string FileName { get; init; } = "";
    public long Length { get; init; }
    public string Extension { get; init; } = "";
    public string Kind { get; init; } = "encrypted";          // encrypted | note
    public string FamilyId { get; init; } = "";
    public string FamilyName { get; init; } = "";
    public double Confidence { get; init; }
    public string Detail { get; init; } = "";
    public string Status { get; init; } = DecryptStatus.NoSolution;
}

/// <summary>按家族聚合后的扫描结果。</summary>
public sealed class FamilyHit
{
    public string FamilyId { get; init; } = "";
    public string FamilyName { get; init; } = "";
    public string Status { get; init; } = DecryptStatus.NoSolution;
    public string StatusLabel => DecryptStatus.Label(Status);
    public string Algorithm { get; init; } = "";
    public string Tool { get; init; } = "";
    public string Url { get; init; } = "";
    public string Notes { get; init; } = "";
    public int FileCount { get; init; }
    public long TotalBytes { get; init; }
    public List<string> Extensions { get; init; } = new();
    public List<string> SampleFiles { get; init; } = new();
}

public sealed class ScanReport
{
    public string RootPath { get; init; } = "";
    public DateTimeOffset StartedAt { get; init; }
    public TimeSpan Elapsed { get; init; }
    public int FilesInspected { get; init; }
    public long BytesInspected { get; init; }
    public int EncryptedFileCount => Findings.Count(f => f.Kind == "encrypted");
    public long EncryptedBytes => Findings.Where(f => f.Kind == "encrypted").Sum(f => f.Length);
    public int NoteCount => Findings.Count(f => f.Kind == "note");
    public List<ScanFinding> Findings { get; init; } = new();
    public List<FamilyHit> Families { get; init; } = new();
    public List<string> Notes { get; init; } = new();
    public string? DominantFamilyName => Families.Count > 0 ? Families.OrderByDescending(f => f.FileCount).First().FamilyName : null;
}

/// <summary>引擎参数的界面描述。</summary>
public sealed class EngineOption
{
    public string Key { get; init; } = "";
    public string Label { get; init; } = "";
    public string DefaultValue { get; init; } = "";
    public IReadOnlyList<string> Choices { get; init; } = Array.Empty<string>();
    public string Help { get; init; } = "";
    public bool IsChoice => Choices.Count > 0;
}

/// <summary>调用引擎时传入的全部输入。</summary>
public sealed class EngineRequest
{
    /// <summary>主密钥材料（原始字节，含义由引擎决定：AES 密钥 / RC4 密钥 / XOR 密钥等）。</summary>
    public byte[]? Key { get; init; }

    /// <summary>口令文本（当 derivation 选项不是 raw 时参与派生）。</summary>
    public string? Passphrase { get; init; }

    /// <summary>被 RSA 等公钥算法加密的会话密钥块（用于 rsa-unwrap）。</summary>
    public byte[]? KeyBlob { get; init; }

    /// <summary>PKCS#1 / PKCS#8 私钥（DER 或 PEM 文本），用于 rsa-unwrap。</summary>
    public string? PrivateKeyText { get; init; }

    /// <summary>已知明文样本（原始文件头部），用于 keystream-recovery 或 key-search 校验。</summary>
    public byte[]? KnownPlaintext { get; init; }

    /// <summary>与 KnownPlaintext 对应的密文（keystream-recovery 必需）。</summary>
    public byte[]? KnownCiphertext { get; init; }

    /// <summary>加密文件样本（至少一个分组的头部），key-search 用于验证候选密钥。</summary>
    public byte[]? CipherSample { get; init; }

    public IReadOnlyDictionary<string, string> Options { get; init; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public string GetOption(string key, string fallback)
    {
        if (Options.TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v)) return v.Trim();
        return fallback;
    }

    public int GetInt(string key, int fallback) => int.TryParse(GetOption(key, fallback.ToString()), out var i) ? i : fallback;

    public bool GetBool(string key, bool fallback) => bool.TryParse(GetOption(key, fallback.ToString()), out var b) ? b : fallback;
}

public sealed class EngineResult
{
    public bool Success { get; init; }
    public string Message { get; init; } = "";
    /// <summary>解密后的文件内容（文件型引擎）。</summary>
    public byte[]? Data { get; init; }
    /// <summary>恢复出的密钥（密钥恢复型引擎）。</summary>
    public byte[]? KeyOut { get; init; }
    /// <summary>0..1 的置信度，基于文件签名 / 填充合法性等启发式。</summary>
    public double Confidence { get; init; }
    public string? ArtifactText { get; init; }

    public static EngineResult Ok(byte[] data, string message, double confidence = 0.9) =>
        new() { Success = true, Data = data, Message = message, Confidence = confidence };

    public static EngineResult OkKey(byte[] key, string message, string? artifactText = null) =>
        new() { Success = true, KeyOut = key, Message = message, Confidence = 1.0, ArtifactText = artifactText };

    public static EngineResult Fail(string message) => new() { Success = false, Message = message };
}