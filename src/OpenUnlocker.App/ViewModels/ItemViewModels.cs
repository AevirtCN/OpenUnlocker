// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using OpenUnlocker.Core.Database;
using OpenUnlocker.Core.Engines;
using OpenUnlocker.Core.Models;
using OpenUnlocker.Core.Services;

namespace OpenUnlocker.App.ViewModels;

public static class Format
{
    public static string Size(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:0.0} KB";
        if (bytes < 1024L * 1024 * 1024) return $"{bytes / 1024.0 / 1024.0:0.0} MB";
        return $"{bytes / 1024.0 / 1024.0 / 1024.0:0.00} GB";
    }
}

/// <summary>扫描结果里按家族聚合的一项。</summary>
public sealed class FamilyGroupVM
{
    public FamilyGroupVM(FamilyHit hit)
    {
        Family = hit;
        Name = hit.FamilyName;
        CountText = $"{hit.FileCount:N0} 个文件 · {Format.Size(hit.TotalBytes)}";
        ExtensionsText = string.Join("  ", hit.Extensions);
        BadgeText = hit.StatusLabel;
        AlgorithmText = "加密算法：" + hit.Algorithm;
        AdviceText = "建议：" + hit.Notes;
        ToolText = string.IsNullOrEmpty(hit.Tool) ? "" : $"推荐工具：{hit.Tool}  |  {hit.Url}";
        SamplesText = hit.SampleFiles.Count == 0 ? "" : "样例：" + string.Join("；", hit.SampleFiles.Take(3));
    }

    public FamilyHit Family { get; }
    public string Name { get; }
    public string CountText { get; }
    public string BadgeText { get; }
    public string ExtensionsText { get; }
    public string AlgorithmText { get; }
    public string AdviceText { get; }
    public string ToolText { get; }
    public string SamplesText { get; }
}

/// <summary>扫描明细里的一条记录。</summary>
public sealed class FindingVM
{
    public FindingVM(ScanFinding f)
    {
        FileName = f.FileName;
        DetailText = $"{(f.Kind == "note" ? "勒索信" : "加密文件")} · {f.FamilyName} · {f.Detail}";
        PathText = f.FullPath;
        SizeText = f.Kind == "note" ? "" : Format.Size(f.Length);
    }

    public string FileName { get; }
    public string DetailText { get; }
    public string PathText { get; }
    public string SizeText { get; }
}

/// <summary>下拉框里的一个引擎选项。</summary>
public sealed class EngineChoiceVM
{
    public EngineChoiceVM(string id, string name, string description, bool needsKey)
    {
        Id = id;
        DisplayName = name;
        Description = description;
        NeedsKey = needsKey;
    }

    public string Id { get; }
    public string DisplayName { get; }
    public string Description { get; }
    public bool NeedsKey { get; }
}

/// <summary>解密日志里的一条记录。</summary>
public sealed class DecryptItemVM
{
    public DecryptItemVM(DecryptProgress p)
    {
        FileName = Path.GetFileName(p.SourcePath);
        if (p.Status == "ok")
        {
            Badge = "成功";
            Title = FileName;
            DetailText = $"→ {p.OutputPath}\n{p.Message}（置信度 {p.Confidence:0.00}，输出 {Format.Size(p.OutputBytes)}）";
        }
        else if (p.Status == "skipped")
        {
            Badge = "跳过";
            Title = FileName;
            DetailText = p.Message;
        }
        else
        {
            Badge = "失败";
            Title = FileName;
            DetailText = p.Message;
        }
    }

    public string Title { get; }
    public string Badge { get; }
    public string DetailText { get; }
    public string FileName { get; }
}

/// <summary>勒索软件库列表项。</summary>
public sealed class FamilyItemVM
{
    public FamilyItemVM(RansomwareFamily family)
    {
        Family = family;
        Name = family.Name;
        AliasesText = family.Aliases.Count > 0 ? string.Join(" / ", family.Aliases) : "无别名";
        ExtensionsText = family.ExtensionSummary;
        StatusLabel = family.StatusLabel;
        AlgorithmText = family.Algorithm;
        DetailText = RecoveryGuide.DescribeFamily(family);
        ToolText = string.IsNullOrEmpty(family.Tool) ? "—" : family.Tool;
        UrlText = string.IsNullOrEmpty(family.Url) ? "—" : family.Url;
        NotesText = family.Notes;
        NotesNamesText = family.NoteNames.Count > 0 ? string.Join("  ", family.NoteNames) : "—";
        FirstSeenText = string.IsNullOrEmpty(family.FirstSeen) ? "—" : family.FirstSeen;
        EngineText = family.HasInternalEngine ? $"内置引擎：{family.Engine}" : "外部工具 / 无内置引擎";
        SearchIndex = string.Join(" | ", new[] { family.Name, string.Join(" ", family.Aliases), string.Join(" ", family.Extensions), family.Tool, family.Algorithm, family.Notes, family.Id }).ToLowerInvariant();
    }

    public RansomwareFamily Family { get; }
    public string Name { get; }
    public string AliasesText { get; }
    public string ExtensionsText { get; }
    public string StatusLabel { get; }
    public string AlgorithmText { get; }
    public string DetailText { get; }
    public string ToolText { get; }
    public string UrlText { get; }
    public string NotesText { get; }
    public string NotesNamesText { get; }
    public string FirstSeenText { get; }
    public string EngineText { get; }
    public string SearchIndex { get; }
}

/// <summary>“加密方法与引擎”页里展示的引擎说明。</summary>
public sealed class EngineInfoVM
{
    public EngineInfoVM(IFileDecryptEngine e)
    {
        Name = e.Name;
        Category = e.Category;
        Id = e.Id;
        Description = e.Description;
        NeedsKeyText = e.NeedsKeyMaterial ? "需要密钥材料" : "无需密钥";
        var parts = e.Options.Select(o => o.IsChoice ? $"{o.Label}：{string.Join("/", o.Choices)}（默认 {o.DefaultValue}）" : $"{o.Label}（默认 {o.DefaultValue}）");
        OptionsText = e.Options.Count == 0 ? "无参数" : string.Join("；", parts);
    }

    public EngineInfoVM(IKeyRecoveryEngine e)
    {
        Name = e.Name;
        Category = "密钥恢复";
        Id = e.Id;
        Description = e.Description;
        NeedsKeyText = "密钥恢复引擎";
        var parts = e.Options.Select(o => o.IsChoice ? $"{o.Label}：{string.Join("/", o.Choices)}（默认 {o.DefaultValue}）" : $"{o.Label}（默认 {o.DefaultValue}）");
        OptionsText = e.Options.Count == 0 ? "无参数" : string.Join("；", parts);
    }

    public string Name { get; }
    public string Category { get; }
    public string Id { get; }
    public string Description { get; }
    public string NeedsKeyText { get; }
    public string OptionsText { get; }
    public string OptionsLine => "参数：" + OptionsText;
}