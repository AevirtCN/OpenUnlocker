// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using OpenUnlocker.Core.Models;

namespace OpenUnlocker.Core.Services;

public sealed record GuideStep(int Order, string Title, string Body);

/// <summary>通用应急恢复流程与按家族的处置建议文本。</summary>
public static class RecoveryGuide
{
    public static IReadOnlyList<GuideStep> GeneralSteps { get; } = new List<GuideStep>
    {
        new(1, "立刻断开网络并隔离受感染设备",
            "拔掉网线、关闭 Wi-Fi，避免勒索软件继续加密网络共享或加密后窃取数据。不要立刻重装系统——内存与临时目录里可能还留有解密所需的密钥。"),
        new(2, "保留现场：不要删除加密文件与勒索信",
            "加密文件、勒索信（含受害者 ID）、可疑样本、%TEMP%、%APPDATA% 下的可执行文件都要保留；截图勒索界面。它们决定后续能否识别家族与恢复密钥。"),
        new(3, "用 OpenUnlocker 扫描并识别家族",
            "在“扫描识别”页选择磁盘或目录，工具按扩展名与勒索信特征匹配特征库，给出家族、加密算法、可解密状态与推荐工具。"),
        new(4, "优先尝试免费方案",
            "状态为“可免费解密 / 部分可解”的家族，先到 No More Ransom 或厂商解密器页面下载对应工具；本工具内置的密钥恢复引擎适合已经拿到密钥或存在已知明文对/内存转储的场景。"),
        new(5, "检查备份与卷影副本",
            "如 Windows 系统还原点或“以前的版本”未被删除（vssadmin list shadows），可从快照取回文件；OneDrive / 网盘 / 离线备份同样优先。"),
        new(6, "内存取证（Windows 7 时代或较弱实现有效）",
            "若设备尚未重启，可先用进程转储工具保存可疑进程内存，再用“内存转储密钥搜索”引擎寻找 AES/RC4 会话密钥；WannaCry 在 Win7/2008 上可用 WanaKiwi 从内存恢复私钥。"),
        new(7, "保留样本，等待后续解密器",
            "现代勒索（AES+ChaCha20/Curve25519 等）在密码学上没有捷径，不要支付赎金。保留加密文件与勒索信，关注 No More Ransom 与 ID Ransomware 的更新。"),
        new(8, "解密时坚持“只写副本、不覆盖原件”",
            "OpenUnlocker 默认把解密结果写到独立目录，输出文件名去掉勒索扩展名，重名时在扩展名前插入 .restored；加密原件默认始终保留，确认结果无误后再自行清理。"),
    };

    public static string DescribeFamily(RansomwareFamily family)
    {
        var lines = new List<string>
        {
            $"{family.Name}（{(family.Aliases.Count > 0 ? string.Join(" / ", family.Aliases) : "无别名")}）",
            $"首次出现：{family.FirstSeen}",
            $"加密算法：{family.Algorithm}",
            $"解密状态：{family.StatusLabel}",
        };
        if (!string.IsNullOrEmpty(family.Tool)) lines.Add($"推荐工具：{family.Tool}");
        if (!string.IsNullOrEmpty(family.Url)) lines.Add($"参考链接：{family.Url}");
        if (!string.IsNullOrEmpty(family.Notes)) lines.Add($"说明：{family.Notes}");
        if (family.Extensions.Count > 0) lines.Add($"加密扩展名：{string.Join(" ", family.Extensions)}");
        return string.Join(Environment.NewLine, lines);
    }
}