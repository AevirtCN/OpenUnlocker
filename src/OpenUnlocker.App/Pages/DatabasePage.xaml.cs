// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using Microsoft.UI.Xaml.Controls;
using OpenUnlocker.App.ViewModels;

namespace OpenUnlocker.App.Pages;

public sealed partial class DatabasePage : Page
{
    public DatabaseViewModel ViewModel { get; } = new();

    public DatabasePage()
    {
        InitializeComponent();
        StatusCombo.ItemsSource = ViewModel.StatusFilters;
        StatusCombo.SelectedItem = ViewModel.StatusFilter;
    }

    private void Status_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (StatusCombo.SelectedItem is string status) ViewModel.StatusFilter = status;
    }
}