// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using System.Diagnostics;
using OpenUnlocker.Core.Database;
using OpenUnlocker.Core.Engines;
using OpenUnlocker.Core.Models;

namespace OpenUnlocker.Core.Services;

public sealed class DecryptJob
{
    public IReadOnlyList<string> Files { get; init; } = Array.Empty<string>();
    /// <summary>用于计算相对路径的基准目录；为空时只使用文件名。</summary>
    public string? BaseDirectory { get; init; }
    public IFileDecryptEngine? Engine { get; init; }
    public EngineRequest EngineRequest { get; init; } = new();
    /// <summary>输出目录；为空时写在每个文件旁边（绝不覆盖已存在的文件）。</summary>
    public string OutputDirectory { get; init; } = "";
    /// <summary>成功解密后删除加密文件。默认关闭，工具始终遵循“先保留原件”。</summary>
    public bool DeleteEncryptedOnSuccess { get; init; }
    /// <summary>去掉文件名末尾的已知勒索扩展名。</summary>
    public bool StripRansomwareExtension { get; init; } = true;
    public int MaxFileSizeMb { get; init; } = 1024;
    /// <summary>并行处理的文件数；1 表示逐个处理（默认），大于 1 时多个文件同时解密（输出写入会加锁，结果仍按输入顺序汇总）。</summary>
    public int MaxDegreeOfParallelism { get; init; } = 1;
    public Action<DecryptProgress>? OnProgress { get; init; }
    public CancellationToken CancellationToken { get; init; } = CancellationToken.None;
}

public sealed class DecryptProgress
{
    public int Index { get; init; }
    public int Total { get; init; }
    public string SourcePath { get; init; } = "";
    public string Status { get; init; } = "ok";          // ok | failed | skipped
    public string Message { get; init; } = "";
    public double Confidence { get; init; }
    public long OutputBytes { get; init; }
    public string? OutputPath { get; init; }
}

public sealed class DecryptSummary
{
    public int Total { get; init; }
    public int Succeeded { get; init; }
    public int Failed { get; init; }
    public int Skipped { get; init; }
    public long RestoredBytes { get; init; }
    public TimeSpan Elapsed { get; init; }
    public List<DecryptProgress> Items { get; init; } = new();
}

/// <summary>
/// 批量解密服务：逐个文件读入 → 交给引擎 → 写出到独立位置。
/// 安全约定：永不直接覆盖输入文件；默认保留加密原件；输出文件名去掉勒索扩展名，若重名则追加 .restored / 序号。
/// </summary>
public sealed class DecryptService
{
    private readonly RansomwareDatabase? _db;

    public DecryptService(RansomwareDatabase? db = null) => _db = db;

    public DecryptSummary Run(DecryptJob job)
    {
        if (job.Engine == null || job.Engine is not { } engine)
            throw new InvalidOperationException("未指定解密引擎");
        if (job.Files.Count == 0)
            return new DecryptSummary { Total = 0 };

        var sw = Stopwatch.StartNew();
        var items = new DecryptProgress[job.Files.Count];
        int ok = 0, failed = 0, skipped = 0;
        long restoredBytes = 0;
        var outputGate = new object();
        var progressGate = new object();

        void Record(DecryptProgress progress)
        {
            items[progress.Index] = progress;
            switch (progress.Status)
            {
                case "ok": Interlocked.Increment(ref ok); Interlocked.Add(ref restoredBytes, progress.OutputBytes); break;
                case "skipped": Interlocked.Increment(ref skipped); break;
                default: Interlocked.Increment(ref failed); break;
            }
            // 并行解密时多个线程同时回调进度；串行化回调，避免控制台输出交错或 UI 回调重入
            lock (progressGate) job.OnProgress?.Invoke(progress);
        }

        DecryptProgress SafeProcess(int i)
        {
            var file = job.Files[i];
            try
            {
                return ProcessOne(job, engine, file, i, outputGate);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                return new DecryptProgress { Index = i, Total = job.Files.Count, SourcePath = file, Status = "failed", Message = "意外错误：" + ex.Message };
            }
        }

        if (job.MaxDegreeOfParallelism > 1 && job.Files.Count > 1)
        {
            Parallel.For(0, job.Files.Count, new ParallelOptions
            {
                MaxDegreeOfParallelism = job.MaxDegreeOfParallelism,
                CancellationToken = job.CancellationToken,
            }, i => Record(SafeProcess(i)));
        }
        else
        {
            for (var i = 0; i < job.Files.Count; i++)
            {
                job.CancellationToken.ThrowIfCancellationRequested();
                Record(SafeProcess(i));
            }
        }

        return new DecryptSummary
        {
            Total = job.Files.Count,
            Succeeded = ok,
            Failed = failed,
            Skipped = skipped,
            RestoredBytes = restoredBytes,
            Elapsed = sw.Elapsed,
            Items = items.ToList(),
        };
    }

    private DecryptProgress ProcessOne(DecryptJob job, IFileDecryptEngine engine, string file, int index, object outputGate)
    {
        DecryptProgress Fail(string msg, string status = "failed") => new()
        {
            Index = index, Total = job.Files.Count, SourcePath = file, Status = status, Message = msg
        };

        if (!File.Exists(file)) return Fail("文件不存在", "skipped");
        var info = new FileInfo(file);
        if (info.Length == 0) return Fail("文件为空", "skipped");
        if (info.Length > (long)job.MaxFileSizeMb * 1024 * 1024)
            return Fail($"文件超过单文件上限 {job.MaxFileSizeMb} MB，已跳过（可调高 MaxFileSizeMb）", "skipped");

        byte[] data;
        try { data = File.ReadAllBytes(file); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Fail("读取失败：" + ex.Message);
        }

        var result = engine.Decrypt(data, job.EngineRequest);
        if (!result.Success || result.Data == null)
            return Fail(string.IsNullOrEmpty(result.Message) ? "引擎未返回明文" : result.Message);

        if (result.Data.Length == 0)
            return Fail("解密结果为空，已放弃写出");

        string outputPath;
        lock (outputGate)
        {
            // 选目标文件名与写出在同一把锁内完成：并行解密时多个源文件映射到同一目标名也不会互相覆盖
            outputPath = BuildOutputPath(job, file);
            try
            {
                var dir = Path.GetDirectoryName(outputPath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllBytes(outputPath, result.Data);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                return Fail("写出失败：" + ex.Message);
            }
        }

        if (job.DeleteEncryptedOnSuccess)
        {
            try { File.Delete(file); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* 保留原件即可 */ }
        }

        return new DecryptProgress
        {
            Index = index,
            Total = job.Files.Count,
            SourcePath = file,
            Status = "ok",
            Message = result.Message,
            Confidence = result.Confidence,
            OutputBytes = result.Data.Length,
            OutputPath = outputPath,
        };
    }

    private string BuildOutputPath(DecryptJob job, string inputPath)
    {
        string relative;
        if (!string.IsNullOrEmpty(job.BaseDirectory))
        {
            try { relative = Path.GetRelativePath(job.BaseDirectory!, inputPath); }
            catch (ArgumentException) { relative = Path.GetFileName(inputPath); }
            if (relative.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relative)) relative = Path.GetFileName(inputPath);
        }
        else
        {
            relative = Path.GetFileName(inputPath);
        }

        var dir = string.IsNullOrEmpty(job.OutputDirectory)
            ? Path.GetDirectoryName(inputPath) ?? "."
            : Path.Combine(job.OutputDirectory, Path.GetDirectoryName(relative) ?? "");

        var name = Path.GetFileName(relative);
        if (job.StripRansomwareExtension && _db != null)
        {
            // 可能叠了多层扩展名（如 a.docx.locky.locky），逐层剥离已知识别库中的勒索扩展名
            for (var guard = 0; guard < 4; guard++)
            {
                var ext = Path.GetExtension(name);
                if (ext.Length == 0 || !_db.IsKnownExtension(ext)) break;
                var candidate = name[..^ext.Length];
                if (candidate.Length == 0 || candidate.EndsWith('.')) break;
                name = candidate;
            }
        }

        var target = Path.Combine(dir, name);
        if (string.Equals(Path.GetFullPath(target), Path.GetFullPath(inputPath), StringComparison.OrdinalIgnoreCase))
        {
            // 输出目标就是输入文件本身：强制改名，绝不覆盖原件
            var ext2 = Path.GetExtension(name);
            var stem = ext2.Length > 0 ? name[..^ext2.Length] : name;
            target = Path.Combine(dir, stem + ".restored" + ext2);
        }

        if (!File.Exists(target)) return target;

        var ext3 = Path.GetExtension(name);
        var stem3 = ext3.Length > 0 ? name[..^ext3.Length] : name;
        var withSuffix = Path.Combine(dir, stem3 + ".restored" + ext3);
        if (!File.Exists(withSuffix)) return withSuffix;
        for (var n = 2; n < 10000; n++)
        {
            var candidate = Path.Combine(dir, $"{stem3}.restored{n}{ext3}");
            if (!File.Exists(candidate)) return candidate;
        }
        return Path.Combine(dir, $"{stem3}.{Guid.NewGuid():N}{ext3}");
    }
}