using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WarnFlip.Core;
using WarnFlip.Localization;

namespace WarnFlip.Views;

/// <summary>
/// 常用后缀行。
///
/// 这个控件不认识「操作目标」，也不碰输入框：
/// 点标签只抛事件，写进哪个框由主窗口决定。这样后缀行与目标状态机互不依赖。
///
/// 列表不预置任何条目——与「不预设用户身份」同源（D-006）。
/// </summary>
public partial class SuffixBar : UserControl
{
    private readonly List<string> _items = new();
    private TextBox? _addBox;
    private bool _chipsEnabled = true;

    /// <summary>用户点了某个后缀标签。只请求写入，不代表提交。</summary>
    public event EventHandler<string>? SuffixClicked;

    /// <summary>新增了一个条目（供上层持久化）。</summary>
    public event EventHandler<string>? SuffixAdded;

    /// <summary>删除一个条目（供上层持久化）。</summary>
    public event EventHandler<string>? SuffixRemoved;

    /// <summary>需要在状态栏显示的一句话（校验失败等）。</summary>
    public event EventHandler<string>? Notice;

    /// <summary>用户点了标签行右侧的「参考」，请求打开后缀参考窗口。</summary>
    public event EventHandler? CatalogRequested;

    private void CatalogLink_Click(object sender, RoutedEventArgs e) =>
        CatalogRequested?.Invoke(this, EventArgs.Empty);

    public SuffixBar()
    {
        InitializeComponent();
        Rebuild();
    }

    public IReadOnlyList<string> Items => _items;

    /// <summary>语言切换后重建标签，让悬停提示与右键菜单也跟着换语言。</summary>
    public void RefreshTexts() => Rebuild();

    /// <summary>整批替换（启动时从设置载入）。</summary>
    public void SetItems(IEnumerable<string> items)
    {
        _items.Clear();
        _items.AddRange(items);
        Rebuild();
    }

    /// <summary>无操作目标时标签置灰；[+] 仍然可用——加后缀是配置，不是应用。</summary>
    public void SetChipsEnabled(bool enabled)
    {
        if (_chipsEnabled == enabled)
            return;

        _chipsEnabled = enabled;
        Rebuild();
    }

    // ============ 重建 ============

    private void Rebuild()
    {
        ChipPanel.Children.Clear();

        foreach (var suffix in _items)
            ChipPanel.Children.Add(CreateChip(suffix));

        ChipPanel.Children.Add(_addBox ?? (UIElement)CreateAddButton());
    }

    private UIElement CreateChip(string suffix)
    {
        var button = new Button
        {
            Content = suffix,
            Focusable = false, // 不抢输入框焦点，否则操作目标会丢
            IsEnabled = _chipsEnabled,
            Margin = new Thickness(0, 0, 4, 4),
            Padding = new Thickness(8, 3, 8, 3),
            Cursor = Cursors.Hand,
            ToolTip = LocalizationService.Get("SuffixTip")
        };

        button.Click += (_, _) => SuffixClicked?.Invoke(this, suffix);
        button.ContextMenu = CreateChipMenu(suffix);
        return button;
    }

    private ContextMenu CreateChipMenu(string suffix)
    {
        var menu = new ContextMenu();
        var delete = new MenuItem { Header = LocalizationService.Get("SuffixDelete") };
        delete.Click += (_, _) => RemoveSuffix(suffix);
        menu.Items.Add(delete);
        return menu;
    }

    private Button CreateAddButton()
    {
        var button = new Button
        {
            Content = "+",
            Focusable = false,
            Margin = new Thickness(0, 0, 4, 4),
            Padding = new Thickness(10, 3, 10, 3),
            ToolTip = LocalizationService.Get("SuffixAddTip")
        };

        button.Click += (_, _) => BeginAdd();
        return button;
    }

    // ============ 新增 ============

    private void BeginAdd()
    {
        if (_addBox is not null)
        {
            _addBox.Focus();
            return;
        }

        _addBox = new TextBox
        {
            Width = 120,
            Margin = new Thickness(0, 0, 4, 4),
            VerticalContentAlignment = VerticalAlignment.Center
        };

        _addBox.KeyDown += AddBox_KeyDown;
        _addBox.LostFocus += AddBox_LostFocus;

        Rebuild();
        _addBox.Focus();
    }

    private void AddBox_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter:
                CommitAdd();
                e.Handled = true;
                break;

            case Key.Escape:
                EndAdd();
                e.Handled = true;
                break;
        }
    }

    private void AddBox_LostFocus(object sender, RoutedEventArgs e)
    {
        // 点别处 = 放弃输入
        if (_addBox is not null)
            EndAdd();
    }

    private enum AddOutcome
    {
        Added,
        Duplicate,
        Invalid,
    }

    /// <summary>
    /// 加入一条后缀的唯一入口。[+] 与参考窗口都走这里：
    /// 规范化 → 查重 → 加入，不允许多一套判断。
    /// </summary>
    private AddOutcome AddCore(string raw, out string notice)
    {
        notice = string.Empty;

        if (!SuffixPalette.TryNormalize(raw, out var normalized, out var error))
        {
            notice = error;
            return AddOutcome.Invalid;
        }

        if (SuffixPalette.Contains(_items, normalized))
        {
            notice = string.Format(LocalizationService.Get("SuffixDuplicate"), normalized);
            return AddOutcome.Duplicate;
        }

        _items.Add(normalized);
        SuffixAdded?.Invoke(this, normalized);
        return AddOutcome.Added;
    }

    /// <summary>
    /// 供参考窗口调用。成功返回 true 并刷新标签；失败把原因写进 notice。
    /// </summary>
    public bool TryAddSuffix(string raw, out string notice)
    {
        var added = AddCore(raw, out notice) == AddOutcome.Added;

        if (added)
            Rebuild();

        return added;
    }

    private void CommitAdd()
    {
        if (_addBox is null)
            return;

        var outcome = AddCore(_addBox.Text, out var notice);

        if (outcome == AddOutcome.Invalid)
        {
            // 名字不合法时保留输入框，让用户直接改
            Notice?.Invoke(this, notice);
            _addBox.Focus();
            _addBox.SelectAll();
            return;
        }

        if (outcome == AddOutcome.Duplicate)
            Notice?.Invoke(this, notice);

        EndAdd();
    }

    private void EndAdd()
    {
        var box = _addBox;

        // 先置空再重建：避免 Rebuild 触发的 LostFocus 递归进来
        _addBox = null;

        if (box is not null)
        {
            box.KeyDown -= AddBox_KeyDown;
            box.LostFocus -= AddBox_LostFocus;
        }

        Rebuild();
    }

    // ============ 删除 ============

    private void RemoveSuffix(string suffix)
    {
        if (!_items.Remove(suffix))
            return;

        SuffixRemoved?.Invoke(this, suffix);
        Rebuild();
    }
}
