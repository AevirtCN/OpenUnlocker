// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using OpenUnlocker.App.Services;
using OpenUnlocker.App.ViewModels;

namespace OpenUnlocker.App.Pages;

public sealed partial class ScanPage : Page
{
    public ScanViewModel ViewModel { get; } = new();

    public ScanPage()
    {
        InitializeComponent();
    }

    private async void Browse_Click(object sender, RoutedEventArgs e)
    {
        var folder = await PickerService.PickFolderAsync();
        if (!string.IsNullOrEmpty(folder)) ViewModel.FolderPath = folder;
    }

    private async void Scan_Click(object sender, RoutedEventArgs e)
    {
        await ViewModel.StartScanAsync();
    }
}