// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace OpenUnlocker.Core.Util;

/// <summary>Small helpers for hex / base64 / text conversions used by the engines and the UI.</summary>
public static class Hex
{
    public static string ToHex(ReadOnlySpan<byte> data) => Convert.ToHexString(data).ToLowerInvariant();

    /// <summary>Parses hex text (whitespace, dashes and 0x prefixes are ignored). Returns null on invalid input.</summary>
    public static byte[]? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var sb = new StringBuilder(text.Length);
        var i = 0;
        while (i < text.Length)
        {
            if (char.IsWhiteSpace(text[i]) || text[i] == '-' || text[i] == ':' || text[i] == '_') { i++; continue; }
            if (text[i] == '0' && i + 1 < text.Length && (text[i + 1] == 'x' || text[i + 1] == 'X')) { i += 2; continue; }
            sb.Append(text[i]);
            i++;
        }
        if (sb.Length == 0 || sb.Length % 2 != 0) return null;
        try { return Convert.FromHexString(sb.ToString()); }
        catch (FormatException) { return null; }
    }

    public static string ToBase64(ReadOnlySpan<byte> data) => Convert.ToBase64String(data);

    public static byte[]? FromBase64(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        try { return Convert.FromBase64String(text.Trim()); }
        catch (FormatException) { return null; }
    }

    public static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text);
}

/// <summary>Byte helpers shared by the cipher engines.</summary>
public static class ByteOps
{
    public static void IncrementBigEndian(Span<byte> counter)
    {
        for (var i = counter.Length - 1; i >= 0; i--)
        {
            if (++counter[i] != 0) break;
        }
    }

    public static bool IsAllZero(ReadOnlySpan<byte> data)
    {
        foreach (var b in data) if (b != 0) return false;
        return true;
    }

    /// <summary>Shannon entropy in bits per byte (0..8).</summary>
    public static double Entropy(ReadOnlySpan<byte> data)
    {
        if (data.Length == 0) return 0;
        Span<int> counts = stackalloc int[256];
        foreach (var b in data) counts[b]++;
        double e = 0;
        double total = data.Length;
        for (var i = 0; i < 256; i++)
        {
            if (counts[i] == 0) continue;
            var p = counts[i] / total;
            e -= p * Math.Log2(p);
        }
        return e;
    }

    public static uint ReadUInt32BigEndian(ReadOnlySpan<byte> data) => BinaryPrimitives.ReadUInt32BigEndian(data);
}