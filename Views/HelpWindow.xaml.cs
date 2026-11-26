using System;
using System.Windows;
using System.Windows.Interop;
using WarnFlip.Localization;
using WarnFlip.Platform;
using WarnFlip.Themes;

namespace WarnFlip.Views;

/// <summary>
/// 说明窗口。
///
/// 非模态，不锁死主窗口；主窗口关闭时由 Owner 关系自动关闭。
/// 正文来自 <c>Resources/Help/{culture}.txt</c>；该语言还没有正文时显示占位文字。
/// </summary>
public partial class HelpWindow : Window
{
    public HelpWindow()
    {
        InitializeComponent();

        BodyText.Text = TextResource.Load("Help", "HelpPlaceholder");
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        ShellInterop.SetDarkTitleBar(new WindowInteropHelper(this).Handle, ThemeService.IsDark);
    }
}
