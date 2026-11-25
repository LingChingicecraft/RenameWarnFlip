using System;
using System.Windows;
using System.Windows.Interop;
using WarnFlip.Platform;
using WarnFlip.Themes;

namespace WarnFlip.Views;

/// <summary>
/// 程序目录不可写时的启动询问。
///
/// 只有两个出口：「仍然使用」和「退出」。
/// 直接关窗口视为退出——不可写时不保存任何东西，默认走更保守的一侧。
/// </summary>
public partial class ReadOnlyModeWindow : Window
{
    private ReadOnlyModeWindow()
    {
        InitializeComponent();
    }

    /// <summary>询问用户。返回 true 表示仍在只读模式下继续使用。</summary>
    public static bool Ask()
    {
        var window = new ReadOnlyModeWindow();
        window.ShowDialog();
        return window._continueRequested;
    }

    private bool _continueRequested;

    private void Continue_Click(object sender, RoutedEventArgs e)
    {
        _continueRequested = true;
        Close();
    }

    private void Exit_Click(object sender, RoutedEventArgs e) => Close();

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        ShellInterop.SetDarkTitleBar(new WindowInteropHelper(this).Handle, ThemeService.IsDark);
    }
}
