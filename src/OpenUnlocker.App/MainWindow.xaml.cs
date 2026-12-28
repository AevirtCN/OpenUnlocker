// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using System.IO;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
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

        ApplyBrandIcon();

        NavView.SelectedItem = NavScan;
    }

    /// <summary>
    /// 任务栏 / Alt+Tab 使用 exe 内嵌图标（csproj 的 ApplicationIcon），这里再给窗口与自绘标题栏套上同一枚「断开的 O 环」图标。
    /// 图标文件缺失时静默退回原来的字形徽标，不影响启动。
    /// </summary>
    private void ApplyBrandIcon()
    {
        try
        {
            string assets = Path.Combine(AppContext.BaseDirectory, "Assets");
            string ico = Path.Combine(assets, "AppIcon.ico");
            if (File.Exists(ico))
            {
                AppWindow.SetIcon(ico);
            }

            string png = Path.Combine(assets, "AppIcon.png");
            if (File.Exists(png))
            {
                TitleBarBadge.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
                TitleBarBadge.CornerRadius = new CornerRadius(0);
                TitleBarIcon.Source = new BitmapImage(new Uri(png));
                TitleBarIcon.Visibility = Visibility.Visible;
                TitleBarGlyph.Visibility = Visibility.Collapsed;
            }
        }
        catch
        {
            // 忽略：保留默认字形徽标
        }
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