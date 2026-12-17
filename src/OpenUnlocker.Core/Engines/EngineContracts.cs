// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using OpenUnlocker.Core.Models;

namespace OpenUnlocker.Core.Engines;

/// <summary>把密文整体还原为明文的文件型引擎。</summary>
public interface IFileDecryptEngine
{
    string Id { get; }
    string Name { get; }
    /// <summary>算法大类：AES / RC4 / XOR / Keystream。</summary>
    string Category { get; }
    string Description { get; }
    /// <summary>是否必须由用户提供密钥材料（Key / Passphrase）。</summary>
    bool NeedsKeyMaterial { get; }
    IReadOnlyList<EngineOption> Options { get; }
    EngineResult Decrypt(byte[] data, EngineRequest request);
}

/// <summary>从密钥材料 / 内存转储 / 私钥等输入中恢复出密钥的引擎。</summary>
public interface IKeyRecoveryEngine
{
    string Id { get; }
    string Name { get; }
    string Description { get; }
    IReadOnlyList<EngineOption> Options { get; }
    EngineResult Recover(byte[] material, EngineRequest request);
}