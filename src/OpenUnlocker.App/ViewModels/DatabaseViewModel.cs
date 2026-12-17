// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 OpenUnlocker contributors

using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using OpenUnlocker.Core.Models;

namespace OpenUnlocker.App.ViewModels;

/// <summary>“勒索软件库”页：搜索与按状态筛选。</summary>
public sealed class DatabaseViewModel : ObservableObject
{
    private readonly List<FamilyItemVM> _all;

    public ObservableCollection<FamilyItemVM> Items { get; } = new();
    public IReadOnlyList<string> StatusFilters { get; } = new[] { "全部状态", "可免费解密", "部分可解", "需要专属密钥", "暂无方案" };

    public string HeaderText { get; }

    public DatabaseViewModel()
    {
        var db = App.Database;
        _all = db.Families
            .Select(f => new FamilyItemVM(f))
            .OrderByDescending(f => f.Family.Rank())
            .ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        HeaderText = $"共收录 {db.Families.Count} 个家族 · {db.ExtensionCount} 个扩展名特征 · {db.Methods.Count} 类加密方案 · 特征库更新于 {db.Updated}";

        _selectedFamily = null;
        ApplyFilter();
    }

    private string _searchText = "";
    public string SearchText
    {
        get => _searchText;
        set
        {
            if (Set(ref _searchText, value)) ApplyFilter();
        }
    }

    private string _statusFilter = "全部状态";
    public string StatusFilter
    {
        get => _statusFilter;
        set
        {
            if (Set(ref _statusFilter, value)) ApplyFilter();
        }
    }

    private FamilyItemVM? _selectedFamily;
    public FamilyItemVM? SelectedFamily
    {
        get => _selectedFamily;
        set
        {
            if (Set(ref _selectedFamily, value))
            {
                OnPropertyChanged(nameof(HasSelection));
                OnPropertyChanged(nameof(DetailVisibility));
                OnPropertyChanged(nameof(EmptySelectionVisibility));
            }
        }
    }

    public bool HasSelection => SelectedFamily != null;
    public Visibility DetailVisibility => SelectedFamily != null ? Visibility.Visible : Visibility.Collapsed;
    public Visibility EmptySelectionVisibility => SelectedFamily == null ? Visibility.Visible : Visibility.Collapsed;

    private string _countText = "";
    public string CountText
    {
        get => _countText;
        private set => Set(ref _countText, value);
    }

    private string _emptyText = "";
    public string EmptyText
    {
        get => _emptyText;
        private set => Set(ref _emptyText, value);
    }

    private void ApplyFilter()
    {
        var query = (SearchText ?? "").Trim().ToLowerInvariant();
        var status = StatusFilter ?? "全部状态";
        Items.Clear();

        foreach (var item in _all)
        {
            if (status != "全部状态" && item.StatusLabel != status) continue;
            if (query.Length > 0 && !item.SearchIndex.Contains(query)) continue;
            Items.Add(item);
        }

        CountText = $"显示 {Items.Count} / {_all.Count} 个家族";
        EmptyText = Items.Count == 0 ? "没有匹配的家族。可尝试更短的关键词（如扩展名 .locky、家族名 Ryuk）。" : "";
        if (SelectedFamily != null && !Items.Contains(SelectedFamily)) SelectedFamily = null;
    }
}

internal static class FamilyExtensions
{
    /// <summary>用于列表排序的“关注度”权重：可免费解密 > 部分可解 > 需要密钥 > 暂无方案。</summary>
    public static int Rank(this RansomwareFamily f) => f.Status switch
    {
        DecryptStatus.Free => 4,
        DecryptStatus.Partial => 3,
        DecryptStatus.KeyRequired => 2,
        _ => 1,
    };
}