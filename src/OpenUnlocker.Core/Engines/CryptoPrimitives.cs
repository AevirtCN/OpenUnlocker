// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using System.Security.Cryptography;

namespace OpenUnlocker.Core.Engines;

/// <summary>各引擎共用的密钥派生与流变换原语。</summary>
public static class CryptoPrimitives
{
    public static readonly string[] Derivations =
    {
        "raw", "md5", "sha1", "sha256", "sha384", "sha512", "pbkdf2-sha1", "pbkdf2-sha256", "pbkdf2-sha512"
    };

    /// <summary>
    /// 按指定的派生方式把输入材料转成指定长度的密钥。
    /// raw 时要求长度匹配（过长截断，过短抛错）。
    /// </summary>
    public static byte[] DeriveKey(byte[] material, string derivation, int lengthBytes, byte[]? salt = null, int iterations = 0)
    {
        if (material.Length == 0) throw new ArgumentException("密钥材料为空", nameof(material));
        switch (derivation.ToLowerInvariant())
        {
            case "":
            case "raw":
                if (material.Length == lengthBytes) return material;
                if (material.Length > lengthBytes) return material[..lengthBytes];
                throw new ArgumentException($"原始密钥长度不足：需要 {lengthBytes} 字节，实际 {material.Length} 字节");
            case "md5": return Expand(HashAlgorithmName.MD5, material, lengthBytes);
            case "sha1": return Expand(HashAlgorithmName.SHA1, material, lengthBytes);
            case "sha256": return Expand(HashAlgorithmName.SHA256, material, lengthBytes);
            case "sha384": return Expand(HashAlgorithmName.SHA384, material, lengthBytes);
            case "sha512": return Expand(HashAlgorithmName.SHA512, material, lengthBytes);
            case "pbkdf2-sha1": return Rfc2898DeriveBytes.Pbkdf2(material, salt ?? Array.Empty<byte>(), iterations > 0 ? iterations : 1000, HashAlgorithmName.SHA1, lengthBytes);
            case "pbkdf2-sha256": return Rfc2898DeriveBytes.Pbkdf2(material, salt ?? Array.Empty<byte>(), iterations > 0 ? iterations : 1000, HashAlgorithmName.SHA256, lengthBytes);
            case "pbkdf2-sha512": return Rfc2898DeriveBytes.Pbkdf2(material, salt ?? Array.Empty<byte>(), iterations > 0 ? iterations : 1000, HashAlgorithmName.SHA512, lengthBytes);
            default:
                throw new ArgumentException($"不支持的密钥派生方式：{derivation}");
        }
    }

    private static byte[] Expand(HashAlgorithmName alg, byte[] material, int length)
    {
        using var hash = IncrementalHash.CreateHash(alg);
        var output = new List<byte>(length + 64);
        var block = material;
        var counter = 0;
        while (output.Count < length)
        {
            hash.AppendData(block);
            if (counter > 0) hash.AppendData(BitConverter.GetBytes(counter));
            block = hash.GetHashAndReset();
            output.AddRange(block);
            counter++;
        }
        return output.GetRange(0, length).ToArray();
    }

    /// <summary>把密钥流按（可重复的）方式作用到数据上：xor / add / sub。</summary>
    public static byte[] ApplyKeystream(ReadOnlySpan<byte> data, ReadOnlySpan<byte> keystream, string mode, bool repeat)
    {
        if (keystream.Length == 0) throw new ArgumentException("密钥流为空");
        var output = new byte[data.Length];
        var limit = repeat ? data.Length : Math.Min(data.Length, keystream.Length);
        switch (mode.ToLowerInvariant())
        {
            case "xor":
                for (var i = 0; i < limit; i++) output[i] = (byte)(data[i] ^ keystream[i % keystream.Length]);
                break;
            case "add": // 加密：c = (p + k) & 0xFF  =>  解密：p = (c - k) & 0xFF
                for (var i = 0; i < limit; i++) output[i] = (byte)(data[i] - keystream[i % keystream.Length]);
                break;
            case "sub": // 加密：c = (p - k) & 0xFF  =>  解密：p = (c + k) & 0xFF
                for (var i = 0; i < limit; i++) output[i] = (byte)(data[i] + keystream[i % keystream.Length]);
                break;
            default:
                throw new ArgumentException($"不支持的流变换模式：{mode}");
        }
        // 未覆盖的尾部原样保留（repeat=false 且样本短于文件时）
        for (var i = limit; i < data.Length; i++) output[i] = data[i];
        return output;
    }
}