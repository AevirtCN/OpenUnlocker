// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

namespace OpenUnlocker.Core.Engines;

/// <summary>用文件头魔数与可打印文本比例评估“这段数据像不像一个正常文件”。</summary>
public static class FileSignatureInspector
{
    // (名称, 魔数, 偏移)。偏移 0x8001 的 ISO9660 魔数位于第 32769 字节。
    private static readonly (string Name, byte[] Magic, int Offset)[] Magics =
    {
        ("PDF", new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D }, 0),
        ("PNG", new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, 0),
        ("JPEG", new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }, 0),
        ("JPEG", new byte[] { 0xFF, 0xD8, 0xFF, 0xE1 }, 0),
        ("JPEG", new byte[] { 0xFF, 0xD8, 0xFF, 0xDB }, 0),
        ("JPEG", new byte[] { 0xFF, 0xD8, 0xFF, 0xEE }, 0),
        ("GIF", new byte[] { 0x47, 0x49, 0x46, 0x38, 0x39, 0x61 }, 0),
        ("GIF", new byte[] { 0x47, 0x49, 0x46, 0x38, 0x37, 0x61 }, 0),
        ("ZIP/DOCX/XLSX", new byte[] { 0x50, 0x4B, 0x03, 0x04 }, 0),
        ("ZIP(empty)", new byte[] { 0x50, 0x4B, 0x05, 0x06 }, 0),
        ("RAR", new byte[] { 0x52, 0x61, 0x72, 0x21, 0x1A, 0x07 }, 0),
        ("7Z", new byte[] { 0x37, 0x7A, 0xBC, 0xAF, 0x27, 0x1C }, 0),
        ("GZIP", new byte[] { 0x1F, 0x8B, 0x08 }, 0),
        ("BMP", new byte[] { 0x42, 0x4D }, 0),
        ("OLE/DOC/XLS/PPT", new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 }, 0),
        ("RTF", new byte[] { 0x7B, 0x5C, 0x72, 0x74, 0x66 }, 0),
        ("SQLite", new byte[] { 0x53, 0x51, 0x4C, 0x69, 0x74, 0x65, 0x20, 0x66, 0x6F, 0x72, 0x6D, 0x61, 0x74, 0x20, 0x33, 0x00 }, 0),
        ("MZ/EXE/DLL", new byte[] { 0x4D, 0x5A }, 0),
        ("ELF", new byte[] { 0x7F, 0x45, 0x4C, 0x46 }, 0),
        ("WAV/AVI", new byte[] { 0x52, 0x49, 0x46, 0x46 }, 0),
        ("TIFF(LE)", new byte[] { 0x49, 0x49, 0x2A, 0x00 }, 0),
        ("TIFF(BE)", new byte[] { 0x4D, 0x4D, 0x00, 0x2A }, 0),
        ("PSD", new byte[] { 0x38, 0x42, 0x50, 0x53 }, 0),
        ("CAB", new byte[] { 0x4D, 0x53, 0x43, 0x46 }, 0),
        ("ISO", new byte[] { 0x43, 0x44, 0x30, 0x30, 0x31 }, 0x8001),
    };

    private static readonly byte[] Ftyp = { 0x66, 0x74, 0x79, 0x70 }; // "ftyp" @ offset 4 (MP4/MOV/HEIC)

    /// <summary>
    /// 返回 0..1 的“像正常文件”评分，用于对已用密钥解密的结果做可信度评估。
    /// 命中魔数给 0.90–0.99（后接数据的可打印比例越高越高）；纯文本给 0.55–0.90。
    /// </summary>
    public static double Score(ReadOnlySpan<byte> data)
    {
        if (data.Length == 0) return 0;

        foreach (var (_, magic, offset) in Magics)
        {
            if (offset == 0)
            {
                if (data.Length >= magic.Length && data[..magic.Length].SequenceEqual(magic))
                    return 0.90 + 0.09 * PrintableRatio(data);
            }
            else if (data.Length >= offset + magic.Length && data.Slice(offset, magic.Length).SequenceEqual(magic))
            {
                return 0.95;
            }
        }

        if (data.Length >= 12 && data.Slice(4, 4).SequenceEqual(Ftyp)) return 0.90 + 0.09 * PrintableRatio(data);

        if (StartsWithAscii(data, "<?xml") || StartsWithAscii(data, "<!DOCTYPE") || StartsWithAscii(data, "<html") || StartsWithAscii(data, "<HTML"))
            return 0.85;

        var sample = data.Length > 512 ? data[..256] : data;
        if (sample.Length >= 8)
        {
            var ratio = PrintableRatio(sample);
            var zeros = 0;
            foreach (var b in sample) if (b == 0) zeros++;
            if (zeros == 0 && ratio >= 0.90) return 0.55 + 0.35 * ratio;
            if (zeros < sample.Length / 20 && ratio >= 0.80) return 0.4 + 0.3 * ratio;
        }
        return 0;
    }

    /// <summary>
    /// 严格评分：只接受长度 ≥ 4 字节的强魔数、ftyp 或高可信文本，单块随机数据误报率可忽略。
    /// 用于内存密钥搜索等需要在上百万个候选上验证的场合。
    /// </summary>
    public static double StrongScore(ReadOnlySpan<byte> data)
    {
        if (data.Length < 4) return 0;

        foreach (var (_, magic, offset) in Magics)
        {
            if (magic.Length < 4) continue;
            if (offset == 0)
            {
                if (data.Length >= magic.Length && data[..magic.Length].SequenceEqual(magic))
                    return 0.90 + 0.09 * PrintableRatio(data);
            }
            else if (data.Length >= offset + magic.Length && data.Slice(offset, magic.Length).SequenceEqual(magic))
            {
                return 0.95;
            }
        }

        if (data.Length >= 12 && data.Slice(4, 4).SequenceEqual(Ftyp)) return 0.90 + 0.09 * PrintableRatio(data);
        if (StartsWithAscii(data, "<?xml") || StartsWithAscii(data, "<!DOCTYPE") || StartsWithAscii(data, "<html") || StartsWithAscii(data, "<HTML"))
            return 0.85;

        if (data.Length >= 8)
        {
            var sample = data.Length > 512 ? data[..256] : data;
            var ratio = PrintableRatio(sample);
            var zeros = 0;
            foreach (var b in sample) if (b == 0) zeros++;
            if (zeros == 0 && ratio >= 0.95) return 0.55 + 0.35 * ratio;
        }
        return 0;
    }

    /// <summary>返回匹配到的文件类型名称，未匹配返回 null。</summary>
    public static string? Identify(ReadOnlySpan<byte> data)
    {
        if (data.Length < 2) return null;
        foreach (var (name, magic, offset) in Magics)
        {
            if (offset == 0 && data.Length >= magic.Length && data[..magic.Length].SequenceEqual(magic)) return name;
            if (offset > 0 && data.Length >= offset + magic.Length && data.Slice(offset, magic.Length).SequenceEqual(magic)) return name;
        }
        if (data.Length >= 12 && data.Slice(4, 4).SequenceEqual(Ftyp)) return "MP4/MOV";
        if (StartsWithAscii(data, "<?xml")) return "XML";
        if (StartsWithAscii(data, "<!DOCTYPE") || StartsWithAscii(data, "<html") || StartsWithAscii(data, "<HTML")) return "HTML";
        if (data.Length >= 3 && data[0] == 0x1F && data[1] == 0x8B && data[2] == 0x08) return "GZIP";
        if (Score(data) >= 0.55) return "纯文本";
        return null;
    }

    /// <summary>把合法 ASCII 与合法 UTF-8 多字节序列计为“可打印”的比例；随机字节很难通过。</summary>
    public static double PrintableRatio(ReadOnlySpan<byte> sample)
    {
        if (sample.Length == 0) return 0;
        int ok = 0, i = 0;
        while (i < sample.Length)
        {
            var b = sample[i];
            if (b == 0x09 || b == 0x0A || b == 0x0D || (b >= 0x20 && b <= 0x7E)) { ok++; i++; }
            else if (b >= 0xC2 && b <= 0xDF && i + 1 < sample.Length && (sample[i + 1] & 0xC0) == 0x80) { ok += 2; i += 2; }
            else if (b >= 0xE0 && b <= 0xEF && i + 2 < sample.Length && (sample[i + 1] & 0xC0) == 0x80 && (sample[i + 2] & 0xC0) == 0x80) { ok += 3; i += 3; }
            else if (b >= 0xF0 && b <= 0xF4 && i + 3 < sample.Length && (sample[i + 1] & 0xC0) == 0x80 && (sample[i + 2] & 0xC0) == 0x80 && (sample[i + 3] & 0xC0) == 0x80) { ok += 4; i += 4; }
            else i++;
        }
        return ok / (double)sample.Length;
    }

    private static bool StartsWithAscii(ReadOnlySpan<byte> data, string ascii)
    {
        if (data.Length < ascii.Length) return false;
        for (var i = 0; i < ascii.Length; i++)
            if (data[i] != (byte)ascii[i]) return false;
        return true;
    }
}