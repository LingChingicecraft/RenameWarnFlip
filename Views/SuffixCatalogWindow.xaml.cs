using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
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
/// 点条目 = 把它加入常用后缀，走 <see cref="SuffixBar.TryAddSuffix"/>，
/// 与 [+] 是同一条路径（规范化 → 查重 → 持久化）。
///
/// 条目用 Button 承载：可 Tab 聚焦、可回车触发、读屏能念出名字。
/// 「已加入」通过就地更新标记实现，不重建列表——重建会让键盘焦点丢掉。
///
/// 条目顺序沿用 catalog.json 的原始顺序，不排序。
/// </summary>
public partial class SuffixCatalogWindow : Window
{
    private readonly IReadOnlyList<CatalogCategory> _categories;

    /// <summary>当前显示的条目。筛选变化时才重建；条目状态变化就地更新。</summary>
    private readonly ObservableCollection<CatalogItem> _shown = new();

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

    /// <summary>条目。状态可变，变化后靠绑定刷新，不重建容器。</summary>
    private sealed class CatalogItem : INotifyPropertyChanged
    {
        private bool _added;

        public CatalogItem(string text) => Text = text;

        public string Text { get; }

        public bool Added
        {
            get => _added;
            set
            {
                if (_added == value)
                    return;

                _added = value;
                Raise(nameof(Added));
                Raise(nameof(Tip));
            }
        }


        public string Tip => LocalizationService.Get(_added ? "CatalogAdded" : "CatalogAddTip");

        public event PropertyChangedEventHandler? PropertyChanged;

        private void Raise(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public SuffixCatalogWindow()
    {
        InitializeComponent();

        _categories = CatalogStore.Load();
        ItemHost.ItemsSource = _shown;

        BuildCategoryList();
        Reload();
    }

    /// <summary>常用后缀在外面被改动后（加/删），刷新「已加入」标记；不重建容器。</summary>
    public void Reload()
    {
        if (_shown.Count == 0)
        {
            Refresh();
            return;
        }

        var existing = CurrentSuffixes?.Invoke() ?? Array.Empty<string>();

        foreach (var item in _shown)
            item.Added = existing.Contains(item.Text, StringComparer.OrdinalIgnoreCase);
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

        var existing = CurrentSuffixes?.Invoke() ?? Array.Empty<string>();

        _shown.Clear();

        foreach (var text in items)
        {
            _shown.Add(new CatalogItem(text)
            {
                Added = existing.Contains(text, StringComparer.OrdinalIgnoreCase),
            });
        }

        CountText.Text = string.Format(LocalizationService.Get("CatalogResultCount"), _shown.Count);
        EmptyHint.Visibility = _shown.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Chip_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: CatalogItem item })
            return;

        if (item.Added)
            return;

        var notice = AddSuffix?.Invoke(item.Text);

        NoticeText.Text = notice ?? string.Empty;
        NoticeText.Visibility = notice is null ? Visibility.Collapsed : Visibility.Visible;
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
