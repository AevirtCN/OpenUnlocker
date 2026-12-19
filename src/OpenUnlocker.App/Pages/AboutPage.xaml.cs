// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using Microsoft.UI.Xaml.Controls;

namespace OpenUnlocker.App.Pages;

public sealed partial class AboutPage : Page
{
    public AboutPage()
    {
        InitializeComponent();
        var v = typeof(AboutPage).Assembly.GetName().Version;
        VersionText.Text = v is null ? "版本：未知" : $"版本：{v.Major}.{v.Minor}.{v.Build}";
    }
}