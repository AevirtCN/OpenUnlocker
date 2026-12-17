// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using Microsoft.UI.Xaml.Controls;
using OpenUnlocker.App.ViewModels;
using OpenUnlocker.Core.Engines;

namespace OpenUnlocker.App.Pages;

public sealed partial class MethodsPage : Page
{
    public MethodsPage()
    {
        InitializeComponent();

        MethodsList.ItemsSource = App.Database.Methods;
        FileEnginesList.ItemsSource = EngineCatalog.FileEngines.Select(e => new EngineInfoVM(e)).ToList();
        KeyEnginesList.ItemsSource = EngineCatalog.KeyEngines.Select(e => new EngineInfoVM(e)).ToList();
    }
}