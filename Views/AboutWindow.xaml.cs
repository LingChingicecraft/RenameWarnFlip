using System;
using System.Reflection;
using System.Windows;
using System.Windows.Interop;
using WarnFlip.Localization;
using WarnFlip.Platform;
using WarnFlip.Themes;

namespace WarnFlip.Views;

/// <summary>
/// 关于窗口：这是什么、作者、版本、联系方式。
///
/// 正文来自 <c>Resources/About/{culture}.txt</c>；还没有该语言的正文时退回中文。
/// 版本号从程序集读，不在界面上写死。
///
/// 非模态，不锁死主窗口；主窗口关闭时由 Owner 关系自动关闭。
/// </summary>
public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();

        var version = Assembly.GetExecutingAssembly().GetName().Version;
        VersionText.Text = string.Format(
            LocalizationService.Get("VersionLabel"),
            version is null ? "0.0" : version.ToString(3));

        AboutText.Text = TextResource.Load("About", "AboutPlaceholder");
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        ShellInterop.SetDarkTitleBar(new WindowInteropHelper(this).Handle, ThemeService.IsDark);
    }
}
