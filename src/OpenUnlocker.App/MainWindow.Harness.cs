// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors
//
// 宣传素材截图用的自动化巡览：仅在环境变量 OU_SHOT_DIR 存在时启用，
// 正常启动完全不进入该路径。每完成一个界面就用 RenderTargetBitmap 把真实的
// XAML 视觉树渲染成 PNG（不是拼接图、不是设计稿）。

using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using OpenUnlocker.App.Pages;
using Windows.Graphics;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace OpenUnlocker.App;

public sealed partial class MainWindow
{
    public async Task RunHarnessAsync(string shotDir, string demoDir)
    {
        try
        {
            Directory.CreateDirectory(shotDir);
            RootGrid.RequestedTheme = ElementTheme.Light;
            try { AppWindow.Resize(new SizeInt32(1840, 1120)); } catch { }
            await Task.Delay(3000);

            await CaptureAsync(Path.Combine(shotDir, "01-scan-empty.png"));

            if (ContentFrame.Content is ScanPage sp)
            {
                sp.ViewModel.FolderPath = demoDir;
                await sp.ViewModel.StartScanAsync();
                await Task.Delay(1800);
                await CaptureAsync(Path.Combine(shotDir, "02-scan-result.png"));
            }

            NavView.SelectedItem = NavDecrypt;
            await Task.Delay(2000);
            if (ContentFrame.Content is DecryptPage dp)
            {
                var vm = dp.ViewModel;
                vm.OutputDirectory = Path.Combine(shotDir, "Restored");
                await vm.AddEncryptedFromFolderAsync(demoDir);
                var xorFiles = vm.Files.Where(f => f.EndsWith(".xorist", StringComparison.OrdinalIgnoreCase)).ToList();
                vm.ClearFiles();
                vm.AddFiles(xorFiles);
                vm.OutputDirectory = Path.Combine(shotDir, "Restored");
                await Task.Delay(500);
                await CaptureAsync(Path.Combine(shotDir, "03-decrypt-ready.png"));
                await vm.RunDecryptAsync();
                await Task.Delay(1500);
                var sv = FindDescendant<ScrollViewer>(dp);
                if (sv != null)
                {
                    sv.ChangeView(null, 9999, null, true);
                    await Task.Delay(900);
                }
                await CaptureAsync(Path.Combine(shotDir, "04-decrypt-result.png"));
                if (sv != null) sv.ChangeView(null, 0, null, true);
            }

            NavView.SelectedItem = NavDatabase;
            await Task.Delay(2000);
            if (ContentFrame.Content is DatabasePage dbp)
            {
                var vm = dbp.ViewModel;
                vm.SelectedFamily = vm.Items.FirstOrDefault(x => x.Name.Contains("STOP", StringComparison.OrdinalIgnoreCase))
                                    ?? vm.Items.FirstOrDefault();
                await Task.Delay(400);
                FindDescendant<ListView>(dbp)?.ScrollIntoView(vm.SelectedFamily);
                await Task.Delay(900);
                await CaptureAsync(Path.Combine(shotDir, "05-database.png"));
            }

            NavView.SelectedItem = NavMethods;
            await Task.Delay(2000);
            await CaptureAsync(Path.Combine(shotDir, "06-methods.png"));
            if (ContentFrame.Content is MethodsPage mp)
            {
                var sv = FindDescendant<ScrollViewer>(mp);
                if (sv != null)
                {
                    sv.ChangeView(null, 780, null, true);
                    await Task.Delay(900);
                    await CaptureAsync(Path.Combine(shotDir, "07-methods-engines.png"));
                    sv.ChangeView(null, 0, null, true);
                }
            }

            NavView.SelectedItem = NavGuide;
            await Task.Delay(2000);
            await CaptureAsync(Path.Combine(shotDir, "08-guide.png"));

            NavView.SelectedItem = NavAbout;
            await Task.Delay(2000);
            await CaptureAsync(Path.Combine(shotDir, "09-about.png"));

            // 深色主题的一张，用于封面/对比展示
            RootGrid.RequestedTheme = ElementTheme.Dark;
            NavView.SelectedItem = NavDatabase;
            await Task.Delay(1800);
            if (ContentFrame.Content is DatabasePage dbp2)
            {
                var vm = dbp2.ViewModel;
                vm.SelectedFamily = vm.Items.FirstOrDefault(x => x.Name.Contains("WannaCry", StringComparison.OrdinalIgnoreCase))
                                    ?? vm.Items.FirstOrDefault();
                await Task.Delay(400);
                FindDescendant<ListView>(dbp2)?.ScrollIntoView(vm.SelectedFamily);
                await Task.Delay(900);
                await CaptureAsync(Path.Combine(shotDir, "10-database-dark.png"));
            }

            File.WriteAllText(Path.Combine(shotDir, "99-done.txt"), "ok " + DateTime.Now.ToString("s"));
        }
        catch (Exception ex)
        {
            try { File.WriteAllText(Path.Combine(shotDir, "99-error.txt"), ex.ToString()); } catch { }
        }
        Environment.Exit(0);
    }

    private async Task CaptureAsync(string path)
    {
        await Task.Delay(400);
        var rtb = new RenderTargetBitmap();
        await rtb.RenderAsync(RootGrid);
        var pixels = await rtb.GetPixelsAsync();
        var width = (uint)rtb.PixelWidth;
        var height = (uint)rtb.PixelHeight;
        var bytes = new byte[(int)pixels.Length];
        using (var reader = DataReader.FromBuffer(pixels))
        {
            reader.ReadBytes(bytes);
        }
        using var fs = new FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        var ras = fs.AsRandomAccessStream();
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, ras);
        encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, width, height, 96, 96, bytes);
        await encoder.FlushAsync();
        await ras.FlushAsync();
        ras.Dispose();
    }

    private static T? FindDescendant<T>(DependencyObject root) where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T hit) return hit;
            var nested = FindDescendant<T>(child);
            if (nested != null) return nested;
        }
        return null;
    }
}
