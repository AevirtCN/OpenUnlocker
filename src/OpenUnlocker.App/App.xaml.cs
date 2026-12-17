// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using Microsoft.UI.Xaml;
using OpenUnlocker.Core.Database;

namespace OpenUnlocker.App;

public partial class App : Application
{
    /// <summary>主窗口（无边框扩展标题栏时也用于取 HWND 调用系统文件选择器）。</summary>
    public static Window? MainWindow { get; private set; }

    /// <summary>全局共享的勒索软件特征库（内嵌资源，只读）。</summary>
    public static RansomwareDatabase Database { get; } = RansomwareDatabase.LoadDefault();

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var window = new MainWindow();
        MainWindow = window;
        window.Activate();

        // 宣传素材截图模式：仅在显式设置 OU_SHOT_DIR 时启用，正常使用不受影响。
        var shotDir = Environment.GetEnvironmentVariable("OU_SHOT_DIR");
        if (!string.IsNullOrEmpty(shotDir))
        {
            var demoDir = Environment.GetEnvironmentVariable("OU_DEMO_DIR") ?? "";
            _ = window.RunHarnessAsync(shotDir!, demoDir);
        }
    }
}