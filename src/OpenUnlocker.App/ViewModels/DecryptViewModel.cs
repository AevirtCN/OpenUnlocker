// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using System.Collections.ObjectModel;
using System.Text;
using Microsoft.UI.Xaml;
using OpenUnlocker.Core.Engines;
using OpenUnlocker.Core.Models;
using OpenUnlocker.Core.Scanning;
using OpenUnlocker.Core.Services;
using OpenUnlocker.Core.Util;

namespace OpenUnlocker.App.ViewModels;

/// <summary>“解密与密钥恢复”页的状态与命令实现。</summary>
public sealed class DecryptViewModel : ObservableObject
{
    private readonly DecryptService _service = new(App.Database);
    private readonly FileScanner _scanner = new(App.Database);

    public ObservableCollection<EngineChoiceVM> FileEngines { get; } = new();
    public ObservableCollection<EngineChoiceVM> KeyEngines { get; } = new();
    public ObservableCollection<string> Files { get; } = new();
    public ObservableCollection<DecryptItemVM> Results { get; } = new();
    public IReadOnlyList<string> KeyFormats { get; } = new[] { "hex", "base64", "utf8" };

    /// <summary>由页面代码注入：按 "file:选项名" / "key:选项名" 读取动态生成的选项控件当前值。</summary>
    public Func<string, string>? OptionProvider { get; set; }

    public DecryptViewModel()
    {
        foreach (var e in EngineCatalog.FileEngines)
            FileEngines.Add(new EngineChoiceVM(e.Id, e.Name, e.Description, e.NeedsKeyMaterial));
        foreach (var e in EngineCatalog.KeyEngines)
            KeyEngines.Add(new EngineChoiceVM(e.Id, e.Name, e.Description, false));

        _selectedFileEngine = FileEngines[0];
        _selectedKeyEngine = KeyEngines[0];
        _outputDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "OpenUnlocker_Restored");
        UpdateFilesSummary();
    }

    private EngineChoiceVM? _selectedFileEngine;
    public EngineChoiceVM? SelectedFileEngine
    {
        get => _selectedFileEngine;
        set
        {
            if (Set(ref _selectedFileEngine, value))
            {
                OnPropertyChanged(nameof(FileEngineDescription));
                OnPropertyChanged(nameof(KeyMaterialVisibility));
            }
        }
    }

    public string FileEngineDescription => SelectedFileEngine?.Description ?? "";
    public Visibility KeyMaterialVisibility => SelectedFileEngine?.NeedsKey == true ? Visibility.Visible : Visibility.Collapsed;

    private EngineChoiceVM? _selectedKeyEngine;
    public EngineChoiceVM? SelectedKeyEngine
    {
        get => _selectedKeyEngine;
        set
        {
            if (Set(ref _selectedKeyEngine, value)) OnPropertyChanged(nameof(KeyEngineDescription));
        }
    }

    public string KeyEngineDescription => SelectedKeyEngine?.Description ?? "";

    private string _keyMaterialText = "";
    public string KeyMaterialText { get => _keyMaterialText; set => Set(ref _keyMaterialText, value); }

    private string _selectedKeyFormat = "hex";
    public string SelectedKeyFormat { get => _selectedKeyFormat; set => Set(ref _selectedKeyFormat, value); }

    private string _knownPlainFile = "";
    public string KnownPlainFile { get => _knownPlainFile; set => Set(ref _knownPlainFile, value); }

    private string _knownCipherFile = "";
    public string KnownCipherFile { get => _knownCipherFile; set => Set(ref _knownCipherFile, value); }

    private string _plainHint = "";
    public string PlainHint { get => _plainHint; set => Set(ref _plainHint, value); }

    private string _cipherSampleFile = "";
    public string CipherSampleFile { get => _cipherSampleFile; set => Set(ref _cipherSampleFile, value); }

    private string _materialFile = "";
    public string MaterialFile { get => _materialFile; set => Set(ref _materialFile, value); }

    private string _privateKeyText = "";
    public string PrivateKeyText { get => _privateKeyText; set => Set(ref _privateKeyText, value); }

    private string _recoveryResult = "";
    public string RecoveryResult
    {
        get => _recoveryResult;
        private set
        {
            if (Set(ref _recoveryResult, value)) OnPropertyChanged(nameof(RecoveryVisibility));
        }
    }

    public Visibility RecoveryVisibility => string.IsNullOrEmpty(RecoveryResult) ? Visibility.Collapsed : Visibility.Visible;

    private string _outputDirectory = "";
    public string OutputDirectory { get => _outputDirectory; set => Set(ref _outputDirectory, value); }

    private bool _deleteEncrypted;
    public bool DeleteEncrypted { get => _deleteEncrypted; set => Set(ref _deleteEncrypted, value); }

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (Set(ref _isBusy, value)) OnPropertyChanged(nameof(CanRun));
        }
    }

    public bool CanRun => !IsBusy;

    private string _filesSummary = "";
    public string FilesSummary { get => _filesSummary; private set => Set(ref _filesSummary, value); }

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

    public void AddFiles(IEnumerable<string> paths)
    {
        foreach (var p in paths)
        {
            if (string.IsNullOrWhiteSpace(p)) continue;
            if (!Files.Contains(p)) Files.Add(p);
        }
        UpdateFilesSummary();
    }

    public void ClearFiles()
    {
        Files.Clear();
        Results.Clear();
        Summary = "";
        UpdateFilesSummary();
    }

    public async Task AddEncryptedFromFolderAsync(string folder)
    {
        if (!Directory.Exists(folder))
        {
            FilesSummary = "文件夹不存在。";
            return;
        }

        FilesSummary = "正在扫描文件夹并收集被加密文件…";
        try
        {
            var paths = await Task.Run(() =>
            {
                var report = _scanner.Scan(folder);
                return report.Findings.Where(f => f.Kind == "encrypted").Select(f => f.FullPath).ToList();
            });
            AddFiles(paths);
            if (paths.Count == 0) FilesSummary = "该文件夹内未识别到已知扩展名的加密文件。";
        }
        catch (Exception ex)
        {
            FilesSummary = "扫描文件夹失败：" + ex.Message;
        }
    }

    private void UpdateFilesSummary()
    {
        if (Files.Count == 0)
        {
            FilesSummary = "尚未选择文件";
            return;
        }
        long total = 0;
        foreach (var f in Files)
        {
            try { total += new FileInfo(f).Length; } catch { /* 忽略单个文件 */ }
        }
        FilesSummary = $"已选 {Files.Count:N0} 个文件 · {Format.Size(total)}";
    }

    private static byte[]? ParseKeyMaterial(string text, string format) => format.ToLowerInvariant() switch
    {
        "base64" => Hex.FromBase64(text),
        "utf8" => Encoding.UTF8.GetBytes(text),
        _ => Hex.Parse(text),
    };

    private static byte[]? ReadHead(string? path, int maxBytes)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        try
        {
            using var fs = new FileStream(path.Trim(), FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var len = (int)Math.Min(maxBytes, fs.Length);
            if (len <= 0) return null;
            var buffer = new byte[len];
            var read = fs.ReadAtLeast(buffer, len, throwOnEndOfStream: false);
            return read == len ? buffer : buffer[..read];
        }
        catch
        {
            return null;
        }
    }

    /// <summary>读取加密文件样本。iv-suffix 布局的 IV 在文件末尾，必须读完整文件而不是前 512 字节。</summary>
    private static byte[]? ReadCipherSample(string? path, string layout)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        if (!layout.Equals("iv-suffix", StringComparison.OrdinalIgnoreCase)) return ReadHead(path, 512);
        try
        {
            using var fs = new FileStream(path.Trim(), FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            if (fs.Length <= 0 || fs.Length > 128L * 1024 * 1024) return null;
            var all = new byte[fs.Length];
            fs.ReadAtLeast(all, all.Length, throwOnEndOfStream: false);
            return all;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>执行“密钥恢复”引擎：材料文件 + 私钥 + 样本 → 候选密钥（自动填入密钥材料框）。</summary>
    public async Task RecoverKeyAsync()
    {
        if (IsBusy) return;
        var engine = EngineCatalog.FindKeyEngine(SelectedKeyEngine?.Id);
        if (engine == null)
        {
            RecoveryResult = "请选择密钥恢复引擎。";
            return;
        }
        if (string.IsNullOrWhiteSpace(MaterialFile) || !File.Exists(MaterialFile.Trim()))
        {
            RecoveryResult = "请选择材料文件（内存转储 / 被 RSA 加密的密钥块 / 待扫描文件）。";
            return;
        }

        IsBusy = true;
        RecoveryResult = "正在恢复密钥，请稍候…";
        try
        {
            var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var opt in engine.Options)
            {
                var v = OptionProvider?.Invoke("key:" + opt.Key);
                if (!string.IsNullOrWhiteSpace(v)) options[opt.Key] = v;
            }

            var layout = options.TryGetValue("cipherLayout", out var layoutOpt) ? layoutOpt : "raw";
            var request = new EngineRequest
            {
                PrivateKeyText = PrivateKeyText,
                KnownPlaintext = string.IsNullOrWhiteSpace(PlainHint) ? ReadHead(KnownPlainFile, 4096) : Encoding.UTF8.GetBytes(PlainHint.Trim()),
                CipherSample = ReadCipherSample(CipherSampleFile, layout),
                Options = options,
            };
            var path = MaterialFile.Trim();
            var engineId = engine.Id;

            var result = await Task.Run(() =>
            {
                var material = File.ReadAllBytes(path);
                return engine.Recover(material, request);
            });

            RecoveryResult = result.Message;
            if (!result.Success) return;

            if (engineId == "pem-extract")
            {
                if (!string.IsNullOrEmpty(result.ArtifactText)) PrivateKeyText = result.ArtifactText!;
            }
            else if (result.KeyOut is { Length: > 0 })
            {
                KeyMaterialText = Hex.ToHex(result.KeyOut);
                SelectedKeyFormat = "hex";
                // 恢复出 16/24/32 字节对称密钥时，自动切到 AES 引擎便于直接批量解密
                if (SelectedFileEngine is null || SelectedFileEngine.Id is "shortkey-bruteforce" or "xor-bruteforce" or "keystream-recovery")
                {
                    if (result.KeyOut.Length is 16 or 24 or 32)
                    {
                        // 命中 RC4 密钥时切到 rc4-key，其余（AES）切到 aes-key
                        var targetId = result.Message.Contains("位 RC4", StringComparison.Ordinal) ? "rc4-key" : "aes-key";
                        var target = FileEngines.FirstOrDefault(e => e.Id == targetId);
                        if (target != null) SelectedFileEngine = target;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            RecoveryResult = "密钥恢复失败：" + ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>用当前选择的引擎与参数批量解密文件列表。</summary>
    public async Task RunDecryptAsync()
    {
        if (IsBusy) return;
        if (Files.Count == 0)
        {
            Summary = "请先添加要解密的文件（或从文件夹自动收集）。";
            return;
        }

        var engine = EngineCatalog.FindFileEngine(SelectedFileEngine?.Id);
        if (engine == null)
        {
            Summary = "请选择解密引擎。";
            return;
        }
        if (string.IsNullOrWhiteSpace(OutputDirectory))
        {
            Summary = "请选择输出目录。工具不会覆盖加密原件，所有结果写入独立目录。";
            return;
        }

        byte[]? key = null;
        var keyText = KeyMaterialText?.Trim() ?? "";
        if (keyText.Length > 0)
        {
            key = ParseKeyMaterial(keyText, SelectedKeyFormat);
            if (key == null || key.Length == 0)
            {
                Summary = $"密钥材料不是合法的 {SelectedKeyFormat} 文本，请检查格式后重试。";
                return;
            }
        }
        else if (engine.NeedsKeyMaterial)
        {
            Summary = $"引擎“{engine.Name}”需要密钥材料：请在上方填写密钥，或先用密钥恢复引擎恢复。";
            return;
        }

        var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var opt in engine.Options)
        {
            var v = OptionProvider?.Invoke("file:" + opt.Key);
            if (!string.IsNullOrWhiteSpace(v)) options[opt.Key] = v;
        }

        var layout = options.TryGetValue("cipherLayout", out var layoutOpt) ? layoutOpt : "raw";
        var request = new EngineRequest
        {
            Key = key,
            Passphrase = keyText.Length > 0 ? keyText : null,
            KnownPlaintext = string.IsNullOrWhiteSpace(PlainHint) ? ReadHead(KnownPlainFile, 4096) : Encoding.UTF8.GetBytes(PlainHint.Trim()),
            KnownCiphertext = ReadHead(KnownCipherFile, 4096),
            CipherSample = ReadCipherSample(CipherSampleFile, layout),
            Options = options,
        };

        IsBusy = true;
        Summary = "正在解密，请稍候…";
        Results.Clear();
        try
        {
            var files = Files.ToList();
            var outputDir = OutputDirectory.Trim();
            var deleteEncrypted = DeleteEncrypted;
            var progress = new Progress<DecryptProgress>(p => Results.Insert(0, new DecryptItemVM(p)));

            var summary = await Task.Run(() => _service.Run(new DecryptJob
            {
                Files = files,
                Engine = engine,
                EngineRequest = request,
                OutputDirectory = outputDir,
                DeleteEncryptedOnSuccess = deleteEncrypted,
                MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount / 2, 1, 8),
                OnProgress = p => ((IProgress<DecryptProgress>)progress).Report(p),
            }));

            Summary = $"完成：成功 {summary.Succeeded}，失败 {summary.Failed}，跳过 {summary.Skipped}；恢复 {Format.Size(summary.RestoredBytes)}，用时 {summary.Elapsed.TotalSeconds:0.0} 秒。" +
                      (summary.Succeeded > 0 ? $" 输出目录：{outputDir}" : "");
        }
        catch (Exception ex)
        {
            Summary = "解密失败：" + ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }
}