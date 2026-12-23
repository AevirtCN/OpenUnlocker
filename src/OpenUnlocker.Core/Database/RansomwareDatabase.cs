// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using System.Reflection;
using System.Text;
using System.Text.Json;
using OpenUnlocker.Core.Models;

namespace OpenUnlocker.Core.Database;

/// <summary>加载并查询勒索软件特征库（内嵌资源 Data/ransomware-db.json）。</summary>
public sealed class RansomwareDatabase
{
    private readonly Dictionary<string, RansomwareFamily> _byExtension = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, RansomwareFamily> _byId = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<RansomwareFamily> _families;
    private readonly List<EncryptionMethod> _methods;

    public string Updated { get; }
    public string Attribution { get; }
    public IReadOnlyList<RansomwareFamily> Families => _families;
    public IReadOnlyList<EncryptionMethod> Methods => _methods;
    public int ExtensionCount => _byExtension.Count;

    private RansomwareDatabase(RansomwareDatabaseDocument doc)
    {
        Updated = doc.Updated;
        Attribution = doc.Attribution;
        _families = doc.Families;
        _methods = doc.Methods;
        foreach (var family in _families)
        {
            _byId[family.Id] = family;
            foreach (var ext in family.Extensions)
            {
                var normalized = NormalizeExtension(ext);
                if (normalized.Length == 0) continue;
                // 多个家族声明同一扩展名时保留先出现者（库中已按“更具体者在前”排序）
                _byExtension.TryAdd(normalized, family);
            }
        }
    }

    public static RansomwareDatabase LoadDefault()
    {
        var asm = Assembly.GetExecutingAssembly();
        var name = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("ransomware-db.json", StringComparison.OrdinalIgnoreCase))
                   ?? throw new InvalidOperationException("内嵌特征库 ransomware-db.json 缺失");
        using var stream = asm.GetManifestResourceStream(name)!;
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return LoadFromJson(reader.ReadToEnd());
    }

    public static RansomwareDatabase LoadFromJson(string json)
    {
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        };
        var doc = JsonSerializer.Deserialize<RansomwareDatabaseDocument>(json, options)
                  ?? throw new InvalidDataException("特征库 JSON 解析失败");
        return new RansomwareDatabase(doc);
    }

    public static RansomwareDatabase LoadFromFile(string path) => LoadFromJson(File.ReadAllText(path, Encoding.UTF8));

    public RansomwareFamily? FindById(string? id) =>
        !string.IsNullOrEmpty(id) && _byId.TryGetValue(id, out var f) ? f : null;

    public RansomwareFamily? FindByExtension(string? extension)
    {
        var ext = NormalizeExtension(extension ?? "");
        return ext.Length > 0 && _byExtension.TryGetValue(ext, out var f) ? f : null;
    }

    public bool IsKnownExtension(string? extension) => FindByExtension(extension) != null;

    /// <summary>按勒索信文件名 / 内容标记匹配家族，返回置信度排序的候选。</summary>
    public IReadOnlyList<(RansomwareFamily Family, double Confidence, string Reason)> MatchNote(string fileName, string? content)
    {
        var results = new List<(RansomwareFamily, double, string)>();
        var lowerName = fileName.ToLowerInvariant();
        var lowerContent = content?.ToLowerInvariant() ?? "";

        foreach (var f in _families)
        {
            double confidence = 0;
            string reason = "";
            foreach (var pattern in f.NoteNames)
            {
                // 过于通用的文件名（readme.txt / info.txt 等）单独出现不能作为证据，必须结合内容标记
                if (GenericNoteNames.Contains(pattern) || GenericNoteNames.Contains(lowerName)) continue;
                if (WildcardMatch(lowerName, pattern.ToLowerInvariant())) { confidence = Math.Max(confidence, 0.9); reason = $"勒索信文件名匹配 {pattern}"; }
            }
            foreach (var marker in f.NoteMarkers)
            {
                if (lowerContent.Length > 0 && marker.Length >= 4 && lowerContent.Contains(marker.ToLowerInvariant()))
                {
                    confidence = Math.Max(confidence, 0.85);
                    reason = $"勒索信内容包含标记 “{marker}”";
                }
            }
            if (confidence > 0) results.Add((f, confidence, reason));
        }
        return results.OrderByDescending(r => r.Item2).ToList();
    }

    private static readonly HashSet<string> GenericNoteNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "readme.txt", "readme.html", "readme.hta", "readme", "info.txt", "help.txt", "notes.txt",
        "instructions.txt", "how to decrypt.txt", "decrypt.txt", "restore.txt"
    };

    /// <summary>是否是过于通用的勒索信文件名（readme.txt 等），这类名字必须结合内容标记才能判定。</summary>
    public bool IsGenericNoteName(string? fileName) =>
        !string.IsNullOrWhiteSpace(fileName) && GenericNoteNames.Contains(fileName.Trim());

    public static string NormalizeExtension(string extension)
    {
        var e = extension.Trim().ToLowerInvariant();
        if (e.Length == 0) return "";
        if (!e.StartsWith('.')) e = "." + e;
        return e;
    }

    /// <summary>支持 * 与 ? 的简单通配符匹配。</summary>
    public static bool WildcardMatch(string text, string pattern)
    {
        var t = 0;
        var p = 0;
        var star = -1;
        var match = 0;
        while (t < text.Length)
        {
            if (p < pattern.Length && (pattern[p] == '?' || pattern[p] == text[t])) { t++; p++; }
            else if (p < pattern.Length && pattern[p] == '*') { star = p; match = t; p++; }
            else if (star >= 0) { p = star + 1; match++; t = match; }
            else return false;
        }
        while (p < pattern.Length && pattern[p] == '*') p++;
        return p == pattern.Length;
    }
}