using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using WarnFlip.Catalog;
using WarnFlip.Localization;
using WarnFlip.Platform;
using WarnFlip.Themes;

namespace WarnFlip.Views;

/// <summary>
/// 后缀参考窗口：左边分类，右边条目，顶部搜索。
///
/// 点条目 = 把它加入常用后缀。加入走 <see cref="SuffixBar.TryAddSuffix"/>，
/// 与 [+] 是同一条路径（规范化 → 查重 → 持久化）——两份判断早晚会分裂。
///
/// 回执在窗口内部就地表现：已加入的条目直接变暗，不需要看主窗口（主窗口此时被挡住）。
/// 条目顺序沿用 catalog.json 的原始顺序，不排序。
/// </summary>
public partial class SuffixCatalogWindow : Window
{
    private readonly IReadOnlyList<CatalogCategory> _categories;

    /// <summary>当前选中的分类 id；null 表示「全部」。</summary>
    private string? _selectedId;

    /// <summary>读取常用后缀当前内容，用来标记哪些已经加过。</summary>
    public Func<IReadOnlyList<string>>? CurrentSuffixes { get; set; }

    /// <summary>请求加入一条后缀。成功返回 null，失败返回要显示的提示。</summary>
    public Func<string, string?>? AddSuffix { get; set; }

    private sealed record CategoryEntry(string? Id, string Name)
    {
        public override string ToString() => Name;
    }

    private sealed record CatalogItem(string Text, bool Added, string Tip);

    public SuffixCatalogWindow()
    {
        InitializeComponent();

        _categories = CatalogStore.Load();
        BuildCategoryList();
        Reload();
    }

    /// <summary>常用后缀在外面被改动后（加/删），刷新「已加入」标记。</summary>
    public void Reload() => Refresh();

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

        var existing = CurrentSuffixes?.Invoke() ?? Array.Empty<string>();
        var tipAdd = LocalizationService.Get("CatalogAddTip");
        var tipAdded = LocalizationService.Get("CatalogAdded");

        var result = items
            .Select(item =>
            {
                var added = existing.Contains(item, StringComparer.OrdinalIgnoreCase);
                return new CatalogItem(item, added, added ? tipAdded : tipAdd);
            })
            .ToList();

        ItemHost.ItemsSource = result;
        CountText.Text = string.Format(LocalizationService.Get("CatalogResultCount"), result.Count);
        EmptyHint.Visibility = result.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Chip_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: CatalogItem item })
            return;

        // 已经加过的不再重复添加，也不弹提示——条目本身已经变暗说明了这件事
        if (item.Added)
            return;

        var notice = AddSuffix?.Invoke(item.Text);

        NoticeText.Text = notice ?? string.Empty;
        NoticeText.Visibility = notice is null ? Visibility.Collapsed : Visibility.Visible;

        // 成功时靠外部的 SuffixAdded → Reload 刷新；失败时也要刷新一次，保持标记与真实列表一致
        if (notice is not null)
            Refresh();
    }

    private void CategoryList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CategoryList.SelectedItem is not CategoryEntry entry)
            return;

        _selectedId = entry.Id;
        NoticeText.Visibility = Visibility.Collapsed;
        Refresh();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        SearchHint.Visibility = string.IsNullOrEmpty(SearchBox.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;

        NoticeText.Visibility = Visibility.Collapsed;
        Refresh();
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        ShellInterop.SetDarkTitleBar(new WindowInteropHelper(this).Handle, ThemeService.IsDark);
    }
}
