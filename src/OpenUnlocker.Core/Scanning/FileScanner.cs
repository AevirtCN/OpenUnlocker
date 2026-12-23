// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using System.Diagnostics;
using System.Text;
using OpenUnlocker.Core.Database;
using OpenUnlocker.Core.Detection;
using OpenUnlocker.Core.Models;

namespace OpenUnlocker.Core.Scanning;

public sealed class ScanOptions
{
    public bool Recursive { get; init; } = true;
    public int MaxDepth { get; init; } = 32;
    public int MaxFindings { get; init; } = 50000;
    public int MaxNoteReadBytes { get; init; } = 64 * 1024;
    /// <summary>进度回调，参数为“已检查文件数”。</summary>
    public Action<int, long, string>? OnProgress { get; init; }
    public CancellationToken CancellationToken { get; init; } = CancellationToken.None;
}

/// <summary>遍历目录，按扩展名与勒索信特征识别被加密的文件与家族，只读取不修改任何内容。</summary>
public sealed class FileScanner
{
    private readonly RansomwareDatabase _db;

    public FileScanner(RansomwareDatabase db) => _db = db;

    public ScanReport Scan(string root, ScanOptions? options = null)
    {
        options ??= new ScanOptions();
        var sw = Stopwatch.StartNew();
        var startedAt = DateTimeOffset.Now;

        var isSingleFile = File.Exists(root);
        if (!isSingleFile && !Directory.Exists(root))
            throw new DirectoryNotFoundException($"目录不存在：{root}");

        var findings = new List<ScanFinding>();
        var notes = new List<string>();
        var inspected = 0;
        long bytes = 0;

        var enumeration = new EnumerationOptions
        {
            RecurseSubdirectories = options.Recursive,
            IgnoreInaccessible = true,
            MaxRecursionDepth = Math.Max(1, options.MaxDepth),
            AttributesToSkip = 0,
            ReturnSpecialDirectories = false,
        };

        IEnumerable<string> files;
        if (isSingleFile)
        {
            // 支持直接扫描单个文件（CLI `ou scan file` 与 README 的承诺一致）
            files = new[] { Path.GetFullPath(root) };
        }
        else
        {
            try { files = Directory.EnumerateFiles(root, "*", enumeration); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                files = Array.Empty<string>();
            }
        }

        using var enumerator = files.GetEnumerator();
        while (true)
        {
            string current;
            try
            {
                if (!enumerator.MoveNext()) break;
                current = enumerator.Current;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // 枚举器抛错后状态不可靠，继续 MoveNext 可能反复抛错而死循环，直接结束遍历
                break;
            }

            options.CancellationToken.ThrowIfCancellationRequested();
            inspected++;
            if (inspected % 200 == 0) options.OnProgress?.Invoke(inspected, bytes, current);

            try
            {
                var info = new FileInfo(current);
                if (!info.Exists) continue;
                bytes += info.Length;

                // 1) 勒索信：先看文件名，再读头部内容做标记匹配
                var nameMatch = _db.MatchNote(info.Name, null);
                // 通用文件名（readme.txt / info.txt 等）在只看文件名时被故意忽略，必须读内容标记再判定
                if (nameMatch.Count > 0 || _db.IsGenericNoteName(info.Name))
                {
                    var content = TryReadTextHead(current, options.MaxNoteReadBytes);
                    var id = RansomwareIdentifier.IdentifyNote(_db, info.Name, content);
                    if (id.Family != null)
                    {
                        notes.Add(current);
                        if (findings.Count < options.MaxFindings)
                        {
                            findings.Add(new ScanFinding
                            {
                                FullPath = current,
                                FileName = info.Name,
                                Length = info.Length,
                                Extension = Path.GetExtension(info.Name).ToLowerInvariant(),
                                Kind = "note",
                                FamilyId = id.Family.Id,
                                FamilyName = id.Family.Name,
                                Confidence = id.Confidence,
                                Detail = id.Reason,
                                Status = id.Family.Status,
                            });
                        }
                        continue;
                    }
                }

                // 2) 加密文件：按扩展名匹配
                var ext = Path.GetExtension(info.Name);
                if (ext.Length == 0) continue;
                var family = _db.FindByExtension(ext);
                if (family == null) continue;

                byte[]? head = null;
                try
                {
                    head = new byte[64];
                    using var fs = new FileStream(current, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    var read = fs.Read(head, 0, head.Length);
                    if (read < head.Length) Array.Resize(ref head, read);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { head = null; }

                var result = RansomwareIdentifier.IdentifyFile(_db, info.Name, head);
                if (findings.Count < options.MaxFindings)
                {
                    findings.Add(new ScanFinding
                    {
                        FullPath = current,
                        FileName = info.Name,
                        Length = info.Length,
                        Extension = ext.ToLowerInvariant(),
                        Kind = "encrypted",
                        FamilyId = family.Id,
                        FamilyName = family.Name,
                        Confidence = result.Confidence,
                        Detail = result.Reason,
                        Status = family.Status,
                    });
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
            {
                // 单个文件失败不影响整体扫描
            }
        }

        options.OnProgress?.Invoke(inspected, bytes, "");

        var hits = findings
            .Where(f => f.Kind == "encrypted")
            .GroupBy(f => f.FamilyId)
            .Select(g =>
            {
                var family = _db.FindById(g.Key);
                return new FamilyHit
                {
                    FamilyId = g.Key,
                    FamilyName = g.First().FamilyName,
                    Status = g.First().Status,
                    Algorithm = family?.Algorithm ?? "",
                    Tool = family?.Tool ?? "",
                    Url = family?.Url ?? "",
                    Notes = family?.Notes ?? "",
                    FileCount = g.Count(),
                    TotalBytes = g.Sum(x => x.Length),
                    Extensions = g.Select(x => x.Extension).Distinct().OrderBy(x => x).ToList(),
                    SampleFiles = g.Take(8).Select(x => x.FullPath).ToList(),
                };
            })
            .OrderByDescending(h => h.FileCount)
            .ToList();

        return new ScanReport
        {
            RootPath = root,
            StartedAt = startedAt,
            Elapsed = sw.Elapsed,
            FilesInspected = inspected,
            BytesInspected = bytes,
            Findings = findings,
            Families = hits,
            Notes = notes.Take(100).ToList(),
        };
    }

    private static string? TryReadTextHead(string path, int maxBytes)
    {
        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var buffer = new byte[(int)Math.Min(Math.Max(0, maxBytes), Math.Max(0, fs.Length))];
            if (buffer.Length == 0) return "";
            var read = fs.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false);
            if (read == 0) return "";
            // 过滤非文本字节（勒索信也可能是 HTML）
            var text = Encoding.UTF8.GetString(buffer, 0, read);
            return text;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return null;
        }
    }
}