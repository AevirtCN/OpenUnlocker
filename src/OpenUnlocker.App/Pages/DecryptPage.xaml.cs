// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using OpenUnlocker.App.Services;
using OpenUnlocker.App.ViewModels;
using OpenUnlocker.Core.Engines;
using OpenUnlocker.Core.Models;

namespace OpenUnlocker.App.Pages;

public sealed partial class DecryptPage : Page
{
    public DecryptViewModel ViewModel { get; } = new();

    /// <summary>动态生成的引擎选项控件读取器：键为 "file:选项名" / "key:选项名"。</summary>
    private readonly Dictionary<string, Func<string>> _optionGetters = new(StringComparer.OrdinalIgnoreCase);

    public DecryptPage()
    {
        InitializeComponent();

        ViewModel.OptionProvider = key => _optionGetters.TryGetValue(key, out var getter) ? getter() : "";
        KeyFormatCombo.ItemsSource = ViewModel.KeyFormats;
        KeyFormatCombo.SelectedItem = ViewModel.SelectedKeyFormat;

        RebuildFileOptions();
        RebuildKeyOptions();
    }

    private void RebuildFileOptions()
    {
        if (FileOptionsPanel == null) return;
        var engine = EngineCatalog.FindFileEngine(ViewModel.SelectedFileEngine?.Id);
        BuildOptions(FileOptionsPanel, engine?.Options, "file:");
    }

    private void RebuildKeyOptions()
    {
        if (KeyOptionsPanel == null) return;
        var engine = EngineCatalog.FindKeyEngine(ViewModel.SelectedKeyEngine?.Id);
        BuildOptions(KeyOptionsPanel, engine?.Options, "key:");
    }

    /// <summary>按引擎声明的 Options 动态生成一行行参数控件（下拉框或文本框）。</summary>
    private void BuildOptions(StackPanel panel, IReadOnlyList<EngineOption>? options, string prefix)
    {
        foreach (var key in _optionGetters.Keys.Where(k => k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).ToList())
            _optionGetters.Remove(key);
        panel.Children.Clear();
        if (options == null) return;

        foreach (var opt in options)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 3, 0, 3) };
            row.Children.Add(new TextBlock
            {
                Text = opt.Label,
                Width = 230,
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                FontSize = 12,
            });

            Control input;
            if (opt.IsChoice)
            {
                input = new ComboBox
                {
                    Width = 230,
                    ItemsSource = opt.Choices.ToList(),
                    SelectedItem = opt.DefaultValue,
                };
            }
            else
            {
                input = new TextBox { Width = 230, Text = opt.DefaultValue };
            }
            row.Children.Add(input);

            if (!string.IsNullOrEmpty(opt.Help))
            {
                row.Children.Add(new TextBlock
                {
                    Text = opt.Help,
                    FontSize = 11,
                    Opacity = 0.65,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextWrapping = TextWrapping.Wrap,
                    MaxWidth = 380,
                });
            }

            panel.Children.Add(row);
            _optionGetters[prefix + opt.Key] = () => input switch
            {
                ComboBox c => c.SelectedItem?.ToString() ?? opt.DefaultValue,
                TextBox t => t.Text ?? opt.DefaultValue,
                _ => opt.DefaultValue,
            };
        }
    }

    private void FileEngine_SelectionChanged(object sender, SelectionChangedEventArgs e) => RebuildFileOptions();

    private void KeyEngine_SelectionChanged(object sender, SelectionChangedEventArgs e) => RebuildKeyOptions();

    private void KeyFormat_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (KeyFormatCombo.SelectedItem is string format) ViewModel.SelectedKeyFormat = format;
    }

    private async void BrowseKnownPlain_Click(object sender, RoutedEventArgs e)
    {
        var files = await PickerService.PickFilesAsync(multiple: false);
        if (files.Count > 0) ViewModel.KnownPlainFile = files[0];
    }

    private async void BrowseKnownCipher_Click(object sender, RoutedEventArgs e)
    {
        var files = await PickerService.PickFilesAsync(multiple: false);
        if (files.Count > 0) ViewModel.KnownCipherFile = files[0];
    }

    private async void BrowseMaterial_Click(object sender, RoutedEventArgs e)
    {
        var files = await PickerService.PickFilesAsync(multiple: false);
        if (files.Count > 0) ViewModel.MaterialFile = files[0];
    }

    private async void BrowseCipherSample_Click(object sender, RoutedEventArgs e)
    {
        var files = await PickerService.PickFilesAsync(multiple: false);
        if (files.Count > 0) ViewModel.CipherSampleFile = files[0];
    }

    private async void BrowseOutput_Click(object sender, RoutedEventArgs e)
    {
        var folder = await PickerService.PickFolderAsync();
        if (!string.IsNullOrEmpty(folder)) ViewModel.OutputDirectory = folder;
    }

    private async void AddFiles_Click(object sender, RoutedEventArgs e)
    {
        var files = await PickerService.PickFilesAsync(multiple: true);
        ViewModel.AddFiles(files);
    }

    private async void AddFolder_Click(object sender, RoutedEventArgs e)
    {
        var folder = await PickerService.PickFolderAsync();
        if (!string.IsNullOrEmpty(folder)) await ViewModel.AddEncryptedFromFolderAsync(folder);
    }

    private void ClearFiles_Click(object sender, RoutedEventArgs e) => ViewModel.ClearFiles();

    private async void Recover_Click(object sender, RoutedEventArgs e)
    {
        await ViewModel.RecoverKeyAsync();
        // 密钥恢复成功后 VM 会把格式切回 hex，同步下拉框显示
        if (KeyFormatCombo.SelectedItem as string != ViewModel.SelectedKeyFormat)
            KeyFormatCombo.SelectedItem = ViewModel.SelectedKeyFormat;
    }

    private async void Run_Click(object sender, RoutedEventArgs e)
    {
        await ViewModel.RunDecryptAsync();
    }
}