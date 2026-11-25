using System;
using System.Windows;
using System.Windows.Interop;
using WarnFlip.Platform;
using WarnFlip.Themes;

namespace WarnFlip.Views;

/// <summary>
/// 说明窗口。内容尚未编写，当前只有占位文字。
///
/// 非模态，不锁死主窗口；主窗口关闭时由 Owner 关系自动关闭。
/// </summary>
public partial class HelpWindow : Window
{
    public HelpWindow()
    {
        InitializeComponent();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        ShellInterop.SetDarkTitleBar(new WindowInteropHelper(this).Handle, ThemeService.IsDark);
    }
}
