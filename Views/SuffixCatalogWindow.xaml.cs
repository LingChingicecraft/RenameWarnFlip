using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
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
    /// <summary>每批渲染多少条。太大会卡一帧，太小会拖长总时间。</summary>
    private const int RenderChunkSize = 60;

    private IReadOnlyList<CatalogCategory> _categories;

    /// <summary>当前显示的条目。筛选变化时才重建；条目状态变化就地更新。</summary>
    private readonly ObservableCollection<CatalogItem> _shown = new();

    /// <summary>待渲染的完整结果。分块追加，避免一次性造出上千个容器。</summary>
    private List<CatalogItem> _pending = new();
    private int _pendingIndex;

    /// <summary>每次刷新递增；旧批次看到代号变了就自行放弃，防止快速切换时串台。</summary>
    private int _renderGeneration;

    /// <summary>单个条目的平均高度，用来估算还没渲染的那部分要占多高。首次布局后测得。</summary>
    private double _itemHeight;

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

    /// <summary>
    /// 语言切换后重新解析分类名。
    /// 分类名是构造时从语言文件取好存下来的，不重新载入的话，
    /// 开着窗口切语言，左侧会一直停在旧语言上。
    /// 当前选中的分类会保留，不会跳回第一项。
    /// </summary>
    public void ReloadLanguage()
    {
        var previousId = _selectedId;

        _categories = CatalogStore.Load();

        var entries = new List<CategoryEntry>
        {
            new(null, LocalizationService.Get("CatalogAll")),
        };
        entries.AddRange(_categories.Select(category => new CategoryEntry(category.Id, category.Name)));

        CategoryList.ItemsSource = entries;

        // 换了 ItemsSource，选中项已被清空；重新选中会触发 SelectionChanged → Refresh
        var index = previousId is null ? 0 : entries.FindIndex(entry => entry.Id == previousId);
        CategoryList.SelectedIndex = index < 0 ? 0 : index;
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

        // 还没渲染出来的批次也要跟上，否则分块追加时状态是旧的
        foreach (var item in _pending)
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

        // 不默认停在「全部」：那是 975 条的最坏情况。先落到第一个真实分类，
        // 让窗口一出现就是可用的内容，「全部」点一下就有。
        CategoryList.SelectedIndex = entries.Count > 1 ? 1 : 0;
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

        _pending = items
            .Select(text => new CatalogItem(text)
            {
                Added = existing.Contains(text, StringComparer.OrdinalIgnoreCase),
            })
            .ToList();

        _pendingIndex = 0;
        _itemHeight = 0;
        _shown.Clear();
        FillSpacer.Height = 0;

        // 计数与空状态按「找到多少」显示，不等渲染完——
        // 分块填充期间数字应该是对的，不能一边填一边变
        CountText.Text = string.Format(LocalizationService.Get("CatalogResultCount"), _pending.Count);
        EmptyHint.Visibility = _pending.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        _renderGeneration++;
        RenderNextChunk(_renderGeneration);
    }

    /// <summary>
    /// 每次只造一批容器，剩下的交给 Background 优先级：
    /// 界面在批次之间可以处理输入与重绘，不会整窗冻结。
    /// </summary>
    private void RenderNextChunk(int generation)
    {
        // 不要用 IsLoaded 判断：首次 Refresh 发生在窗口显示之前，那时它还是 false，
        // 首批渲染会被自己挡掉。取消靠 OnClosed 递增代号。
        if (generation != _renderGeneration)
            return;

        var end = Math.Min(_pendingIndex + RenderChunkSize, _pending.Count);

        for (; _pendingIndex < end; _pendingIndex++)
            _shown.Add(_pending[_pendingIndex]);

        UpdateSpacer();

        if (_pendingIndex < _pending.Count)
        {
            Dispatcher.BeginInvoke(
                System.Windows.Threading.DispatcherPriority.Background,
                new Action(() => RenderNextChunk(generation)));
        }
    }

    /// <summary>
    /// 用占位块把「还没渲染的部分」的高度先撑起来。
    /// 这样滚动条总长度在填充过程中基本不变，不会一批一缩。
    /// </summary>
    private void UpdateSpacer()
    {
        var remaining = _pending.Count - _pendingIndex;

        if (remaining <= 0 || _shown.Count == 0)
        {
            FillSpacer.Height = 0;
            return;
        }

        if (_itemHeight <= 0)
        {
            // 条目还没量过：等这一帧布局完成再取平均高度
            Dispatcher.BeginInvoke(
                System.Windows.Threading.DispatcherPriority.Render,
                new Action(() =>
                {
                    if (_shown.Count > 0 && ItemHost.ActualHeight > 0)
                        _itemHeight = ItemHost.ActualHeight / _shown.Count;

                    UpdateSpacer();
                }));
            return;
        }

        FillSpacer.Height = Math.Max(0, _itemHeight * remaining);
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

    // ============ 分类栏拖动 ============

    /// <summary>分类栏最小宽度；再小分类名就没法看了。</summary>
    private const double CategoryMinWidth = 140;

    /// <summary>条目区至少留这么宽，否则一拖动就把右侧挤没。</summary>
    private const double ItemsMinWidth = 200;

    private void CategorySplitter_DragDelta(object sender, DragDeltaEventArgs e)
    {
        if (double.IsNaN(CategoryColumn.ActualWidth))
            return;

        var max = Math.Max(CategoryMinWidth, ActualWidth - ItemsMinWidth - 40);
        var next = Math.Clamp(CategoryColumn.ActualWidth + e.HorizontalChange, CategoryMinWidth, max);

        CategoryColumn.Width = new GridLength(next);
    }
    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    protected override void OnClosed(EventArgs e)
    {
        // 关窗后剩余批次自行作废，不再往已销毁的控件里塞条目
        _renderGeneration++;

        base.OnClosed(e);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        ShellInterop.SetDarkTitleBar(new WindowInteropHelper(this).Handle, ThemeService.IsDark);
    }
}
