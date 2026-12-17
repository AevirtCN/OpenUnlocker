// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using Microsoft.UI.Xaml.Controls;
using OpenUnlocker.Core.Services;

namespace OpenUnlocker.App.Pages;

public sealed partial class GuidePage : Page
{
    public GuidePage()
    {
        InitializeComponent();
        StepsList.ItemsSource = RecoveryGuide.GeneralSteps;
    }
}