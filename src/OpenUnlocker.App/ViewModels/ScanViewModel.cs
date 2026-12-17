// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using OpenUnlocker.Core.Models;
using OpenUnlocker.Core.Scanning;

namespace OpenUnlocker.App.ViewModels;

/// <summary>“扫描识别”页的状态与命令实现。</summary>
public sealed class ScanViewModel : ObservableObject
{
    private readonly FileScanner _scanner = new(App.Database);

    public ObservableCollection<FamilyGroupVM> Families { get; } = new();
    public ObservableCollection<FindingVM> Findings { get; } = new();

    private string _folderPath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    public string FolderPath
    {
        get => _folderPath;
        set
        {
            if (Set(ref _folderPath, value)) OnPropertyChanged(nameof(CanScan));
        }
    }

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (Set(ref _isBusy, value)) OnPropertyChanged(nameof(CanScan));
        }
    }

    public bool CanScan => !IsBusy;

    private string _status = "选择要扫描的文件夹。扫描为只读操作，不会修改任何文件。";
    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    private string _summary = "";
    public string Summary
    {
        get => _summary;
        private set
        {
            if (Set(ref _summary, value)) OnPropertyChanged(nameof(ShowSummary));
        }
    }

    public bool ShowSummary => !string.IsNullOrEmpty(Summary);

    private string _advice = "";
    public string Advice
    {
        get => _advice;
        private set => Set(ref _advice, value);
    }

    private string _findingsHeader = "发现明细";
    public string FindingsHeader
    {
        get => _findingsHeader;
        private set => Set(ref _findingsHeader, value);
    }

    private string _familiesHeader = "识别出的家族";
    public string FamiliesHeader
    {
        get => _familiesHeader;
        private set => Set(ref _familiesHeader, value);
    }

    public Visibility ResultVisibility =>
        Families.Count > 0 || Findings.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

    public async Task StartScanAsync()
    {
        if (IsBusy) return;
        if (string.IsNullOrWhiteSpace(FolderPath) || !Directory.Exists(FolderPath))
        {
            Status = "文件夹不存在或未选择，请重新选择要扫描的目录。";
            return;
        }

        IsBusy = true;
        Status = "正在扫描，请稍候…";
        Summary = "";
        Advice = "";
        Families.Clear();
        Findings.Clear();
        FindingsHeader = "发现明细";
        FamiliesHeader = "识别出的家族";
        OnPropertyChanged(nameof(ResultVisibility));

        var root = FolderPath.Trim();
        var progress = new Progress<(int Count, string File)>(p => Status = string.IsNullOrEmpty(p.File)
            ? $"已检查 {p.Count:N0} 个文件，正在汇总…"
            : $"已检查 {p.Count:N0} 个文件… {p.File}");

        try
        {
            var report = await Task.Run(() => _scanner.Scan(root, new ScanOptions
            {
                OnProgress = (count, bytes, file) => ((IProgress<(int, string)>)progress).Report((count, file)),
            }));

            foreach (var hit in report.Families) Families.Add(new FamilyGroupVM(hit));
            foreach (var finding in report.Findings.Take(3000)) Findings.Add(new FindingVM(finding));
            FamiliesHeader = $"识别出的家族（{report.Families.Count}）";
            FindingsHeader = report.Findings.Count > 3000
                ? $"发现明细（显示前 {Findings.Count:N0} 条，共 {report.Findings.Count:N0} 条）"
                : $"发现明细（{report.Findings.Count:N0} 条）";

            Summary = $"扫描 {report.FilesInspected:N0} 个文件（{Format.Size(report.BytesInspected)}）：发现 {report.EncryptedFileCount:N0} 个加密文件（{Format.Size(report.EncryptedBytes)}）、" +
                      $"{report.NoteCount:N0} 个勒索信，识别出 {report.Families.Count} 个家族，用时 {report.Elapsed.TotalSeconds:0.0} 秒。";

            if (report.Families.Count > 0)
            {
                var top = report.Families[0];
                Advice = $"最可能命中的家族：{top.FamilyName}（{top.StatusLabel}）\n" +
                         $"加密算法：{top.Algorithm}\n" +
                         $"建议：{top.Notes}" +
                         (string.IsNullOrEmpty(top.Tool) ? "" : $"\n推荐工具：{top.Tool}") +
                         (string.IsNullOrEmpty(top.Url) ? "" : $"\n参考页面：{top.Url}");
            }

            Status = report.EncryptedFileCount == 0 && report.NoteCount == 0
                ? "扫描完成：未发现已知勒索扩展名或勒索信。若确信文件被加密，请到“勒索软件库”核对扩展名，或把样本提交到 ID Ransomware 进一步识别。"
                : $"扫描完成，用时 {report.Elapsed.TotalSeconds:0.0} 秒。下一步：对照“识别出的家族”的建议，选择免费解密器或到“解密与密钥恢复”尝试内置引擎。";
        }
        catch (Exception ex)
        {
            Status = "扫描失败：" + ex.Message;
        }
        finally
        {
            IsBusy = false;
            OnPropertyChanged(nameof(ResultVisibility));
        }
    }
}