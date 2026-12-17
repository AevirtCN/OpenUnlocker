// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using OpenUnlocker.Core.Database;
using OpenUnlocker.Core.Models;

namespace OpenUnlocker.Core.Detection;

public sealed class IdentificationResult
{
    public RansomwareFamily? Family { get; init; }
    public double Confidence { get; init; }
    public string Reason { get; init; } = "";
    public bool Identified => Family != null;
}

/// <summary>把文件名、扩展名、勒索信内容映射到特征库中的家族。</summary>
public static class RansomwareIdentifier
{
    public static IdentificationResult IdentifyFile(RansomwareDatabase db, string fileName, byte[]? head = null)
    {
        var ext = Path.GetExtension(fileName);
        var byExt = db.FindByExtension(ext);
        if (byExt != null)
        {
            var detail = $"扩展名 {ext.ToLowerInvariant()} 命中 {byExt.Name}";
            if (head != null && head.Length >= 8)
            {
                var headerIsKnownFile = Engines.FileSignatureInspector.Score(head.AsSpan(0, Math.Min(head.Length, 64))) >= 0.8;
                if (!headerIsKnownFile) detail += "；文件头为高熵/非标准格式，符合加密特征";
            }
            return new IdentificationResult { Family = byExt, Confidence = 0.85, Reason = detail };
        }

        var noteMatches = db.MatchNote(fileName, null);
        if (noteMatches.Count > 0)
            return new IdentificationResult { Family = noteMatches[0].Family, Confidence = noteMatches[0].Confidence, Reason = noteMatches[0].Reason };

        return new IdentificationResult();
    }

    public static IdentificationResult IdentifyNote(RansomwareDatabase db, string fileName, string? content)
    {
        var matches = db.MatchNote(fileName, content);
        if (matches.Count == 0) return new IdentificationResult();
        var top = matches[0];
        // 多个家族同时命中时（勒索信模板互相借用很常见），给出说明
        var reason = matches.Count > 1 ? $"{top.Reason}（另有 {matches.Count - 1} 个候选家族）" : top.Reason;
        return new IdentificationResult { Family = top.Family, Confidence = top.Confidence, Reason = reason };
    }
}