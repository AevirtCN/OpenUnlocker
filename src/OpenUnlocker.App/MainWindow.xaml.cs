// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using OpenUnlocker.App.Pages;
using Windows.Graphics;

namespace OpenUnlocker.App;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        try
        {
            AppWindow.Resize(new SizeInt32(1220, 820));
        }
        catch
        {
            // 某些远程桌面 / 窗口尺寸受限的环境下忽略
        }

        NavView.SelectedItem = NavScan;
    }

    private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItemContainer?.Tag is not string tag) return;

        Type? pageType = tag switch
        {
            "scan" => typeof(ScanPage),
            "decrypt" => typeof(DecryptPage),
            "database" => typeof(DatabasePage),
            "methods" => typeof(MethodsPage),
            "guide" => typeof(GuidePage),
            "about" => typeof(AboutPage),
            _ => null,
        };

        if (pageType == null || ContentFrame.CurrentSourcePageType == pageType) return;
        ContentFrame.Navigate(pageType, null, new EntranceNavigationTransitionInfo());
    }
}