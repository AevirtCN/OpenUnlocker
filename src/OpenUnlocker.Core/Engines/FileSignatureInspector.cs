// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using System.Buffers.Binary;
using System.Text;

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
        ("JPEG", new byte[] { 0xFF, 0xD8, 0xFF, 0xE2 }, 0),
        ("JPEG", new byte[] { 0xFF, 0xD8, 0xFF, 0xDB }, 0),
        ("JPEG", new byte[] { 0xFF, 0xD8, 0xFF, 0xEE }, 0),
        ("JPEG", new byte[] { 0xFF, 0xD8, 0xFF, 0xED }, 0),
        ("JPEG2000", new byte[] { 0x00, 0x00, 0x00, 0x0C, 0x6A, 0x50, 0x20, 0x20 }, 0),
        ("GIF", new byte[] { 0x47, 0x49, 0x46, 0x38, 0x39, 0x61 }, 0),
        ("GIF", new byte[] { 0x47, 0x49, 0x46, 0x38, 0x37, 0x61 }, 0),
        ("ZIP/DOCX/XLSX", new byte[] { 0x50, 0x4B, 0x03, 0x04 }, 0),
        ("ZIP(empty)", new byte[] { 0x50, 0x4B, 0x05, 0x06 }, 0),
        ("RAR", new byte[] { 0x52, 0x61, 0x72, 0x21, 0x1A, 0x07 }, 0),
        ("7Z", new byte[] { 0x37, 0x7A, 0xBC, 0xAF, 0x27, 0x1C }, 0),
        ("GZIP", new byte[] { 0x1F, 0x8B, 0x08 }, 0),
        ("BZIP2", new byte[] { 0x42, 0x5A, 0x68 }, 0),
        ("XZ", new byte[] { 0xFD, 0x37, 0x7A, 0x58, 0x5A, 0x00 }, 0),
        ("ZSTD", new byte[] { 0x28, 0xB5, 0x2F, 0xFD }, 0),
        ("BMP", new byte[] { 0x42, 0x4D }, 0),
        ("ICO", new byte[] { 0x00, 0x00, 0x01, 0x00 }, 0),
        ("WMF", new byte[] { 0xD7, 0xCD, 0xC6, 0x9A }, 0),
        ("OLE/DOC/XLS/PPT", new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 }, 0),
        ("RTF", new byte[] { 0x7B, 0x5C, 0x72, 0x74, 0x66 }, 0),
        ("SQLite", new byte[] { 0x53, 0x51, 0x4C, 0x69, 0x74, 0x65, 0x20, 0x66, 0x6F, 0x72, 0x6D, 0x61, 0x74, 0x20, 0x33, 0x00 }, 0),
        ("MZ/EXE/DLL", new byte[] { 0x4D, 0x5A }, 0),
        ("ELF", new byte[] { 0x7F, 0x45, 0x4C, 0x46 }, 0),
        ("WASM", new byte[] { 0x00, 0x61, 0x73, 0x6D, 0x01, 0x00, 0x00, 0x00 }, 0),
        ("Java Class", new byte[] { 0xCA, 0xFE, 0xBA, 0xBE }, 0),
        ("LNK", new byte[] { 0x4C, 0x00, 0x00, 0x00, 0x01, 0x14, 0x02, 0x00 }, 0),
        ("PST/Outlook", new byte[] { 0x21, 0x42, 0x44, 0x4E }, 0),
        ("EVTX", new byte[] { 0x45, 0x6C, 0x66, 0x46, 0x69, 0x6C, 0x65, 0x00 }, 0),
        ("CHM", new byte[] { 0x49, 0x54, 0x53, 0x46 }, 0),
        ("PCAP", new byte[] { 0xD4, 0xC3, 0xB2, 0xA1 }, 0),
        ("PCAP(BE)", new byte[] { 0xA1, 0xB2, 0xC3, 0xD4 }, 0),
        ("WAV/AVI", new byte[] { 0x52, 0x49, 0x46, 0x46 }, 0),
        ("TIFF(LE)", new byte[] { 0x49, 0x49, 0x2A, 0x00 }, 0),
        ("TIFF(BE)", new byte[] { 0x4D, 0x4D, 0x00, 0x2A }, 0),
        ("PSD", new byte[] { 0x38, 0x42, 0x50, 0x53 }, 0),
        ("CAB", new byte[] { 0x4D, 0x53, 0x43, 0x46 }, 0),
        ("FLAC", new byte[] { 0x66, 0x4C, 0x61, 0x43 }, 0),
        ("OGG", new byte[] { 0x4F, 0x67, 0x67, 0x53 }, 0),
        ("MP3(ID3)", new byte[] { 0x49, 0x44, 0x33 }, 0),
        ("MKV/WebM", new byte[] { 0x1A, 0x45, 0xDF, 0xA3 }, 0),
        ("PEM 密钥/证书", Encoding.ASCII.GetBytes("-----BEGIN "), 0),
        ("REG", Encoding.ASCII.GetBytes("Windows Registry Editor Version"), 0),
        ("ISO", new byte[] { 0x43, 0x44, 0x30, 0x30, 0x31 }, 0x8001),
    };

    private static readonly byte[] Ftyp = { 0x66, 0x74, 0x79, 0x70 }; // "ftyp" @ offset 4 (MP4/MOV/HEIC/AVIF)
    private static readonly byte[] RiffTag = { 0x52, 0x49, 0x46, 0x46 }; // "RIFF"
    private static readonly byte[] WebpTag = { 0x57, 0x45, 0x42, 0x50 }; // "WEBP" @ offset 8

    // 供短密钥暴力破解的高速预筛：所有“长度 ≥ 4 且位于偏移 0”的魔数前 4 字节
    private static readonly HashSet<int> Magic4Prefixes = BuildMagic4Prefixes();
    // 长度不足 4 字节的短魔数（MZ、BMP、GZIP、ID3、BZh）
    private static readonly (string Name, byte[] Magic, int Offset)[] ShortMagics =
        Magics.Where(m => m.Offset == 0 && m.Magic.Length < 4).ToArray();

    private static HashSet<int> BuildMagic4Prefixes()
    {
        var set = new HashSet<int>();
        foreach (var (_, magic, offset) in Magics)
        {
            if (offset != 0 || magic.Length < 4) continue;
            set.Add((magic[0] << 24) | (magic[1] << 16) | (magic[2] << 8) | magic[3]);
        }
        return set;
    }

    /// <summary>
    /// 暴力破解的热路径预筛：仅凭前 8 字节判断“这里是否可能是一个文件头或文本开头”。
    /// 返回 true 的候选才需要做完整的 <see cref="Score"/> 计算；它是 Score 命中集合的超集（不会漏掉 Score 能识别的类型）。
    /// </summary>
    public static bool LooksPlausiblePrefix(ReadOnlySpan<byte> head)
    {
        if (head.Length < 4) return false;

        // UTF-8 / UTF-16 BOM
        if (head[0] == 0xEF && head[1] == 0xBB && head[2] == 0xBF) return true;
        if ((head[0] == 0xFF && head[1] == 0xFE) || (head[0] == 0xFE && head[1] == 0xFF)) return true;

        // ISO9660 的魔数位于 0x8001 偏移，前 8 字节是全零的系统区；放行全零开头，避免预筛漏掉光盘镜像
        var allZero = true;
        for (var i = 0; i < 8; i++) if (head[i] != 0) { allZero = false; break; }
        if (allZero) return true;

        // 强魔数前 4 字节 / ftyp @ 4
        var prefix = (head[0] << 24) | (head[1] << 16) | (head[2] << 8) | head[3];
        if (Magic4Prefixes.Contains(prefix)) return true;
        if (head.Length >= 8 && head[4] == 0x66 && head[5] == 0x74 && head[6] == 0x79 && head[7] == 0x70) return true;

        // 短魔数
        foreach (var (_, magic, _) in ShortMagics)
        {
            if (head.Length < magic.Length || head[0] != magic[0]) continue;
            var match = true;
            for (var i = 1; i < magic.Length; i++) if (head[i] != magic[i]) { match = false; break; }
            if (match) return true;
        }

        // 文本开头：8 字节内全部是可打印 ASCII / 常见空白
        if (head.Length >= 8)
        {
            var printable = true;
            for (var i = 0; i < 8; i++)
            {
                var b = head[i];
                if (b == 0x09 || b == 0x0A || b == 0x0D || (b >= 0x20 && b <= 0x7E)) continue;
                printable = false;
                break;
            }
            if (printable) return true;
        }
        return false;
    }

    /// <summary>
    /// 返回 0..1 的“像正常文件”评分，用于对已用密钥解密的结果做可信度评估。
    /// 命中魔数给 0.90–0.99（后接数据的可打印比例越高越高）；纯文本给 0.60–0.96
    /// （上限高于“2 字节弱魔数 + 随机数据”的 0.90，避免纯文本被偶然出现的 MZ/BMP 前缀压过）。
    /// </summary>
    public static double Score(ReadOnlySpan<byte> data)
    {
        if (data.Length == 0) return 0;

        if (IsWebp(data)) return 0.95;

        foreach (var (name, magic, offset) in Magics)
        {
            if (offset == 0)
            {
                if (data.Length >= magic.Length && data[..magic.Length].SequenceEqual(magic))
                {
                    if (magic.Length >= 4) return 0.90 + 0.09 * PrintableRatio(data);
                    // 2–3 字节短魔数（MZ / BMP / GZIP / ID3 / BZh）在 2 字节密钥暴破下必然会被“撞”出来，
                    // 必须通过结构字段复核才计分，否则按未命中继续尝试后面的规则。
                    if (ValidateShortMagic(data, name)) return 0.90 + 0.08 * PrintableRatio(data);
                }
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
            if (zeros == 0 && ratio >= 0.90)
            {
                // 含空格（英文文本的常见词间分隔）的纯文本给小幅加成，用于在同分候选（如短密钥 XOR 得到的另一段可打印文本）间择优
                var hasWordGap = sample.IndexOf((byte)0x20) >= 0;
                return 0.60 + 0.34 * ratio + (hasWordGap ? 0.02 : 0.0);
            }
            if (zeros < sample.Length / 20 && ratio >= 0.80) return 0.4 + 0.3 * ratio;
        }
        return 0;
    }

    /// <summary>
    /// 对 2–3 字节短魔数做结构复核。只看“MZ”/“BM”这类前缀时，2 字节密钥暴破可以在任意密文的开头
    /// 撞出同样的两个字节（65536 种前缀全覆盖），所以必须再由后续头部字段确认。
    /// </summary>
    private static bool ValidateShortMagic(ReadOnlySpan<byte> data, string name)
    {
        switch (name)
        {
            case "MZ/EXE/DLL":
            {
                if (data.Length < 0x40) return false;
                var lfanew = BinaryPrimitives.ReadInt32LittleEndian(data.Slice(0x3C, 4));
                if (lfanew < 0x40 || lfanew > data.Length - 4) return false;
                return data[lfanew] == 0x50 && data[lfanew + 1] == 0x45
                    && data[lfanew + 2] == 0x00 && data[lfanew + 3] == 0x00; // "PE\0\0"
            }
            case "BMP":
            {
                if (data.Length < 26) return false;
                if (data[6] != 0 || data[7] != 0 || data[8] != 0 || data[9] != 0) return false;
                var offBits = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(10, 4));
                if (offBits < 26 || offBits > (uint)data.Length) return false;
                var dibSize = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(14, 4));
                if (dibSize is not (12u or 40u or 52u or 56u or 64u or 108u or 124u)) return false;
                if (dibSize > (uint)(data.Length - 14)) return false;
                var width = BinaryPrimitives.ReadInt32LittleEndian(data.Slice(18, 4));
                var height = BinaryPrimitives.ReadInt32LittleEndian(data.Slice(22, 4));
                return width != 0 && height != 0
                    && Math.Abs((long)width) <= (1 << 20) && Math.Abs((long)height) <= (1 << 20);
            }
            case "GZIP":
                if (data.Length < 10 || data[2] != 0x08) return false;
                return (data[3] & 0xE0) == 0; // 保留标志位必须为 0
            case "MP3(ID3)":
            {
                if (data.Length < 10) return false;
                if (data[3] is < 2 or > 4 || data[3] == 0xFF || data[4] == 0xFF) return false;
                if ((data[5] & 0x0F) != 0) return false;
                if ((data[6] | data[7] | data[8] | data[9]) >= 0x80) return false;
                var tagSize = (data[6] << 21) | (data[7] << 14) | (data[8] << 7) | data[9];
                return tagSize > 0 && tagSize + 10 <= data.Length;
            }
            case "BZIP2":
                if (data.Length < 10) return false;
                if (data[3] < (byte)'1' || data[3] > (byte)'9') return false;
                return data[4] == 0x31 && data[5] == 0x41 && data[6] == 0x59
                    && data[7] == 0x26 && data[8] == 0x53 && data[9] == 0x59; // "1AY&SY"
            default:
                return false;
        }
    }

    /// <summary>
    /// 严格评分：只接受长度 ≥ 4 字节的强魔数、ftyp、WebP 或高可信文本，单块随机数据误报率可忽略。
    /// 用于内存密钥搜索等需要在上百万个候选上验证的场合。
    /// </summary>
    public static double StrongScore(ReadOnlySpan<byte> data)
    {
        if (data.Length < 4) return 0;

        if (IsWebp(data)) return 0.95;

        foreach (var (name, magic, offset) in Magics)
        {
            if (offset == 0)
            {
                if (data.Length >= magic.Length && data[..magic.Length].SequenceEqual(magic))
                {
                    if (magic.Length >= 4) return 0.90 + 0.09 * PrintableRatio(data);
                    if (ValidateShortMagic(data, name)) return 0.90 + 0.08 * PrintableRatio(data);
                }
            }
            else if (magic.Length >= 4 && data.Length >= offset + magic.Length && data.Slice(offset, magic.Length).SequenceEqual(magic))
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
            if (zeros == 0 && ratio >= 0.95) return 0.60 + 0.36 * ratio;
        }
        return 0;
    }

    /// <summary>返回匹配到的文件类型名称，未匹配返回 null。</summary>
    public static string? Identify(ReadOnlySpan<byte> data)
    {
        if (data.Length < 2) return null;
        if (IsWebp(data)) return "WebP";
        foreach (var (name, magic, offset) in Magics)
        {
            if (offset == 0 && data.Length >= magic.Length && data[..magic.Length].SequenceEqual(magic))
            {
                if (magic.Length >= 4 || ValidateShortMagic(data, name)) return name;
            }
            if (offset > 0 && data.Length >= offset + magic.Length && data.Slice(offset, magic.Length).SequenceEqual(magic)) return name;
        }
        if (data.Length >= 12 && data.Slice(4, 4).SequenceEqual(Ftyp))
        {
            var brand = Encoding.ASCII.GetString(data.Slice(8, 4));
            return brand switch
            {
                "avif" or "avis" => "AVIF",
                "heic" or "heix" or "hevc" or "hevx" or "mif1" or "msf1" => "HEIC",
                "qt  " => "MOV(QuickTime)",
                _ => "MP4/MOV",
            };
        }
        if (StartsWithAscii(data, "<?xml")) return "XML";
        if (StartsWithAscii(data, "<!DOCTYPE") || StartsWithAscii(data, "<html") || StartsWithAscii(data, "<HTML")) return "HTML";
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

    private static bool IsWebp(ReadOnlySpan<byte> data) =>
        data.Length >= 12 && data[..4].SequenceEqual(RiffTag) && data.Slice(8, 4).SequenceEqual(WebpTag);

    private static bool StartsWithAscii(ReadOnlySpan<byte> data, string ascii)
    {
        if (data.Length < ascii.Length) return false;
        for (var i = 0; i < ascii.Length; i++)
            if (data[i] != (byte)ascii[i]) return false;
        return true;
    }
}