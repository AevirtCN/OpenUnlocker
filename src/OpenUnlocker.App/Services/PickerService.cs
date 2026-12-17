// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using Windows.Storage.Pickers;

namespace OpenUnlocker.App.Services;

/// <summary>封装 WinUI 3 无打包（unpackaged）模式下的系统文件/文件夹选择器。</summary>
public static class PickerService
{
    public static async Task<string?> PickFolderAsync()
    {
        var picker = new FolderPicker { SuggestedStartLocation = PickerLocationId.Desktop };
        picker.FileTypeFilter.Add("*");
        Init(picker);
        var folder = await picker.PickSingleFolderAsync();
        return folder?.Path;
    }

    public static async Task<IReadOnlyList<string>> PickFilesAsync(bool multiple = true)
    {
        var picker = new FileOpenPicker { SuggestedStartLocation = PickerLocationId.DocumentsLibrary };
        picker.FileTypeFilter.Add("*");
        Init(picker);

        if (!multiple)
        {
            var one = await picker.PickSingleFileAsync();
            return one == null ? Array.Empty<string>() : new[] { one.Path };
        }

        var files = await picker.PickMultipleFilesAsync();
        return files == null ? Array.Empty<string>() : files.Select(f => f.Path).ToList();
    }

    private static void Init(object picker)
    {
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow);
        WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);
    }
}