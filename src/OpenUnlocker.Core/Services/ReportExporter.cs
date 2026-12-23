// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using OpenUnlocker.Core.Models;

namespace OpenUnlocker.Core.Services;

/// <summary>把扫描结果导出为 Markdown 或 JSON 报告，便于应急归档、工单流转与二次处理。</summary>
public static class ReportExporter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static string ToJson(ScanReport report) => JsonSerializer.Serialize(report, JsonOptions);

    public static string ToMarkdown(ScanReport report)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# OpenUnlocker 扫描报告");
        sb.AppendLine();
        sb.AppendLine($"- **扫描目录**：`{(report.RootPath ?? "").Replace("`", "'")}`");
        sb.AppendLine($"- **开始时间**：{report.StartedAt:yyyy-MM-dd HH:mm:ss zzz}");
        sb.AppendLine($"- **用时**：{report.Elapsed.TotalSeconds:0.0} 秒");
        sb.AppendLine($"- **检查文件**：{report.FilesInspected:N0} 个（{FormatSize(report.BytesInspected)}）");
        sb.AppendLine($"- **疑似加密文件**：{report.EncryptedFileCount:N0} 个（{FormatSize(report.EncryptedBytes)}）");
        sb.AppendLine($"- **勒索信 / 说明文件**：{report.NoteCount:N0} 个");
        sb.AppendLine($"- **识别家族**：{report.Families.Count:N0} 个" + (report.DominantFamilyName != null ? $"（占比最高：{report.DominantFamilyName}）" : ""));
        sb.AppendLine();

        sb.AppendLine("## 家族汇总");
        sb.AppendLine();
        if (report.Families.Count == 0)
        {
            sb.AppendLine("未匹配到特征库中的勒索家族。");
        }
        else
        {
            sb.AppendLine("| 家族 | 状态 | 加密文件 | 总大小 | 算法 | 推荐工具 |");
            sb.AppendLine("|---|---|---:|---:|---|---|");
            foreach (var f in report.Families)
            {
                var tool = string.IsNullOrWhiteSpace(f.Tool) ? "—" : Escape(f.Tool);
                if (!string.IsNullOrWhiteSpace(f.Url)) tool = $"[{tool}]({f.Url})";
                sb.AppendLine($"| {Escape(f.FamilyName)} | {Escape(f.StatusLabel)} | {f.FileCount:N0} | {FormatSize(f.TotalBytes)} | {Escape(f.Algorithm)} | {tool} |");
            }
            sb.AppendLine();
            foreach (var f in report.Families)
            {
                var detail = new List<string>();
                if (!string.IsNullOrWhiteSpace(f.Notes)) detail.Add(f.Notes.Trim());
                if (f.Extensions.Count > 0) detail.Add("扩展名：" + string.Join(" ", f.Extensions));
                if (detail.Count > 0)
                {
                    sb.AppendLine($"- **{f.FamilyName}**：" + string.Join(" ", detail));
                }
            }
            if (report.Families.Any(f => !string.IsNullOrWhiteSpace(f.Notes))) sb.AppendLine();
        }

        var encrypted = report.Findings.Where(f => f.Kind == "encrypted").ToList();
        sb.AppendLine("## 加密文件清单");
        sb.AppendLine();
        if (encrypted.Count == 0)
        {
            sb.AppendLine("未发现疑似加密文件。");
        }
        else
        {
            sb.AppendLine("| 文件名 | 家族 | 置信度 | 大小 | 路径 |");
            sb.AppendLine("|---|---|---:|---:|---|");
            foreach (var f in encrypted.Take(500))
            {
                sb.AppendLine($"| {Escape(f.FileName)} | {Escape(string.IsNullOrEmpty(f.FamilyName) ? "未知" : f.FamilyName)} | {f.Confidence:0.00} | {FormatSize(f.Length)} | `{f.FullPath.Replace("|", "\\|")}` |");
            }
            if (encrypted.Count > 500) sb.AppendLine($"\n> 仅列出前 500 项，共 {encrypted.Count:N0} 项；完整清单请导出 JSON 报告。");
        }
        sb.AppendLine();

        var notes = report.Findings.Where(f => f.Kind == "note").ToList();
        if (notes.Count > 0)
        {
            sb.AppendLine("## 勒索信 / 说明文件");
            sb.AppendLine();
            foreach (var n in notes.Take(100))
            {
                sb.AppendLine($"- {Escape(n.FileName)} → {Escape(string.IsNullOrEmpty(n.FamilyName) ? "未知家族" : n.FamilyName)}（{FormatSize(n.Length)}）");
            }
            if (notes.Count > 100) sb.AppendLine($"- …另有 {notes.Count - 100:N0} 个");
            sb.AppendLine();
        }

        if (report.Notes.Count > 0)
        {
            sb.AppendLine("## 扫描说明");
            sb.AppendLine();
            foreach (var note in report.Notes) sb.AppendLine($"- {note}");
            sb.AppendLine();
        }

        sb.AppendLine("---");
        sb.AppendLine("由 [OpenUnlocker](https://github.com/AevirtCN/OpenUnlocker) 生成。解密前请先保留加密原件与内存现场，切勿轻易重启或格式化。");
        return sb.ToString();
    }

    private static string Escape(string? text) =>
        (text ?? "").Replace("|", "\\|").Replace("\r", " ").Replace("\n", " ").Trim();

    private static string FormatSize(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:0.0} KB";
        if (bytes < 1024L * 1024 * 1024) return $"{bytes / 1024.0 / 1024.0:0.0} MB";
        return $"{bytes / 1024.0 / 1024.0 / 1024.0:0.00} GB";
    }
}