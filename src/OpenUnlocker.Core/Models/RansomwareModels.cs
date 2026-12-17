// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using System.Text.Json.Serialization;

namespace OpenUnlocker.Core.Models;

/// <summary>解密可行性的粗分类，用于界面徽章与筛选。</summary>
public static class DecryptStatus
{
    /// <summary>存在公开的免费解密工具 / 已公开离线密钥。</summary>
    public const string Free = "free";
    /// <summary>部分变体或部分场景（例如离线密钥、旧版本、已知明文对）可解。</summary>
    public const string Partial = "partial";
    /// <summary>算法本身没有公开缺陷，需要受害者专属私钥 / 提交样本等待密钥。</summary>
    public const string KeyRequired = "key";
    /// <summary>目前没有公开解密方案（例如密钥被安全擦除或算法无已知弱点）。</summary>
    public const string NoSolution = "none";

    public static string Label(string status) => status switch
    {
        Free => "可免费解密",
        Partial => "部分可解",
        KeyRequired => "需要专属密钥",
        NoSolution => "暂无方案",
        _ => "未知"
    };
}

/// <summary>一条勒索软件家族记录（来自 Data/ransomware-db.json）。</summary>
public sealed class RansomwareFamily
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public List<string> Aliases { get; set; } = new();
    public string FirstSeen { get; set; } = "";
    public List<string> Extensions { get; set; } = new();
    public List<string> NoteNames { get; set; } = new();
    public List<string> NoteMarkers { get; set; } = new();

    /// <summary>加密算法 / 密钥体系的技术描述。</summary>
    public string Algorithm { get; set; } = "";

    /// <summary>free | partial | key | none</summary>
    public string Status { get; set; } = DecryptStatus.KeyRequired;

    /// <summary>内置引擎 id，或 external / none。</summary>
    public string Engine { get; set; } = "external";

    /// <summary>外部工具名称（如有）。</summary>
    public string Tool { get; set; } = "";

    public string Url { get; set; } = "";
    public string Notes { get; set; } = "";

    [JsonIgnore] public string StatusLabel => DecryptStatus.Label(Status);
    [JsonIgnore] public bool HasInternalEngine => !string.IsNullOrEmpty(Engine) && Engine != "external" && Engine != "none";
    [JsonIgnore] public string ExtensionSummary => Extensions.Count == 0 ? "—" : string.Join("  ", Extensions);

    public override string ToString() => Name;
}

/// <summary>一种勒索加密方案（算法层面）及其已知攻击面。</summary>
public sealed class EncryptionMethod
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>密钥体系与文件加密算法。</summary>
    public string Scheme { get; set; } = "";
    /// <summary>解密思路 / 攻击面。</summary>
    public string Attack { get; set; } = "";
    /// <summary>代表家族。</summary>
    public string Families { get; set; } = "";
    /// <summary>OpenUnlocker 中的对应引擎或外部工具。</summary>
    public string Engine { get; set; } = "";
    public string Notes { get; set; } = "";

    [JsonIgnore] public string AttackLine => "解密思路：" + Attack;
    [JsonIgnore] public string FamiliesLine => "代表家族：" + Families;
    [JsonIgnore] public string EngineLine => "对应引擎：" + Engine;
}

/// <summary>ransomware-db.json 的根对象。</summary>
public sealed class RansomwareDatabaseDocument
{
    public int SchemaVersion { get; set; } = 1;
    public string Updated { get; set; } = "";
    public string Attribution { get; set; } = "";
    public List<RansomwareFamily> Families { get; set; } = new();
    public List<EncryptionMethod> Methods { get; set; } = new();
}