using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using WarnFlip.Core;
using WarnFlip.Localization;
using WarnFlip.Platform;
using WarnFlip.Storage;
using WarnFlip.Themes;

namespace WarnFlip.Views;

/// <summary>
/// 高级设置。
///
/// 出口语义：唯一出口是「确定」；Alt+F4 等系统关闭路径同样落盘。
/// 偏好设置没有「取消」这个概念——改了就是改了。
///
/// 所有改动在勾选瞬间就生效（内存），关闭时统一写盘。
/// </summary>
public partial class AdvancedSettingsWindow : Window
{
    private int _selectedMs;
    private bool _isDark;

    /// <summary>周期变化时立即通知主窗口改定时器，不等关闭。</summary>
    public event EventHandler<int>? PollIntervalChanged;

    public AdvancedSettingsWindow(int currentIntervalMs, bool isDark)
    {
        InitializeComponent();

        _selectedMs = PollTiers.Normalize(currentIntervalMs);
        _isDark = isDark;

        BuildTiers();
        BuildThemeOptions();
    }

    // ============ 轮询周期 ============

    private void BuildTiers()
    {
        foreach (var ms in PollTiers.Values)
        {
            var radio = new RadioButton
            {
                Content = $"{LocalizationService.Get(PollTiers.LabelKeyFor(ms))}（{ms} ms）",
                Tag = ms,
                IsChecked = ms == _selectedMs,
                Margin = new Thickness(0, 0, 0, 8)
            };

            // 用 SetResourceReference 而不是 FindResource：切换主题后还要跟着变
            radio.SetResourceReference(ForegroundProperty, "TextBrush");

            // 用 Checked 而不是 Click：键盘方向键切换时也要生效
            radio.Checked += Tier_Checked;
            TierPanel.Children.Add(radio);
        }
    }

    private void Tier_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is not RadioButton { Tag: int ms } || ms == _selectedMs)
            return;

        _selectedMs = ms;

        // 内存即时生效：主窗口的定时器立刻改周期
        PollIntervalChanged?.Invoke(this, ms);
    }

    // ============ 主题 ============

    private void BuildThemeOptions()
    {
        AddThemeOption(LocalizationService.Get("ThemeLight"), isDark: false);
        AddThemeOption(LocalizationService.Get("ThemeDark"), isDark: true);
    }

    private void AddThemeOption(string label, bool isDark)
    {
        var radio = new RadioButton
        {
            Content = label,
            Tag = isDark,
            IsChecked = isDark == _isDark,
            Margin = new Thickness(0, 0, 0, 8)
        };

        radio.SetResourceReference(ForegroundProperty, "TextBrush");
        radio.Checked += Theme_Checked;
        ThemePanel.Children.Add(radio);
    }

    private void Theme_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is not RadioButton { Tag: bool isDark } || isDark == _isDark)
            return;

        _isDark = isDark;

        // 立即替换资源字典，不等「确定」
        ThemeService.Apply(isDark);
    }

    // ============ 标题栏配色 ============

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        ShellInterop.SetDarkTitleBar(new WindowInteropHelper(this).Handle, ThemeService.IsDark);

        // 这个窗口开着时用户可能切主题，标题栏要跟着变
        ThemeService.Changed += OnThemeChanged;
    }

    private void OnThemeChanged(object? sender, bool dark) =>
        ShellInterop.SetDarkTitleBar(new WindowInteropHelper(this).Handle, dark);

    // ============ 出口 ============

    private void ConfirmButton_Click(object sender, RoutedEventArgs e) => Close();

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);

        ThemeService.Changed -= OnThemeChanged;

        // 先 Load 再改单个字段再 Save：以后新增的字段不会被这次写入清空
        var settings = SettingsStore.Load();
        settings.PollIntervalMs = _selectedMs;
        settings.DarkMode = _isDark;
        SettingsStore.Save(settings);
    }
}
