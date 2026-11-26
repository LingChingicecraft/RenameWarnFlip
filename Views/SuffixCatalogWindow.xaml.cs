using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using WarnFlip.Catalog;
using WarnFlip.Localization;
using WarnFlip.Platform;
using WarnFlip.Themes;

namespace WarnFlip.Views;

/// <summary>
/// 后缀参考窗口：左边分类，右边条目，顶部搜索。
///
/// 本轮只做浏览：条目不可点击，也不写入任何配置。
/// 条目顺序沿用 catalog.json 里的原始顺序（相关格式相邻），不排序。
/// </summary>
public partial class SuffixCatalogWindow : Window
{
    private readonly IReadOnlyList<CatalogCategory> _categories;

    /// <summary>当前选中的分类 id；null 表示「全部」。</summary>
    private string? _selectedId;

    /// <summary>侧栏一项。ToString 返回显示名：界面模板与无障碍名称都用它。</summary>
    private sealed record CategoryEntry(string? Id, string Name)
    {
        public override string ToString() => Name;
    }

    public SuffixCatalogWindow()
    {
        InitializeComponent();

        _categories = CatalogStore.Load();
        BuildCategoryList();
        Refresh();
    }

    private void BuildCategoryList()
    {
        var entries = new List<CategoryEntry>
        {
            new(null, LocalizationService.Get("CatalogAll")),
        };

        entries.AddRange(_categories.Select(category => new CategoryEntry(category.Id, category.Name)));

        CategoryList.ItemsSource = entries;
        CategoryList.SelectedIndex = 0;
    }

    private void Refresh()
    {
        var query = SearchBox.Text.Trim();

        IEnumerable<string> items = _selectedId is null
            ? _categories.SelectMany(category => category.Items)
            : _categories.FirstOrDefault(category => category.Id == _selectedId)?.Items
              ?? Array.Empty<string>();

        if (query.Length > 0)
            items = items.Where(item => item.Contains(query, StringComparison.OrdinalIgnoreCase));

        var result = items.ToList();

        ItemHost.ItemsSource = result;
        CountText.Text = string.Format(LocalizationService.Get("CatalogResultCount"), result.Count);
        EmptyHint.Visibility = result.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void CategoryList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CategoryList.SelectedItem is not CategoryEntry entry)
            return;

        _selectedId = entry.Id;
        Refresh();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        SearchHint.Visibility = string.IsNullOrEmpty(SearchBox.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;

        Refresh();
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        ShellInterop.SetDarkTitleBar(new WindowInteropHelper(this).Handle, ThemeService.IsDark);
    }
}
