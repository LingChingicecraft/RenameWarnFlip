using System;
using System.Reflection;
using System.Windows;
using System.Windows.Interop;
using WarnFlip.Localization;
using WarnFlip.Platform;
using WarnFlip.Themes;

namespace WarnFlip.Views;

/// <summary>
/// 关于窗口。内容尚未编写，当前只有版本号与占位文字。
///
/// 非模态，不锁死主窗口；主窗口关闭时由 Owner 关系自动关闭。
/// </summary>
public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();

        // 版本号从程序集读，不在界面上写死
        var version = Assembly.GetExecutingAssembly().GetName().Version;
        VersionText.Text = string.Format(
            LocalizationService.Get("VersionLabel"),
            version is null ? "0.0" : version.ToString(3));
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        ShellInterop.SetDarkTitleBar(new WindowInteropHelper(this).Handle, ThemeService.IsDark);
    }
}
