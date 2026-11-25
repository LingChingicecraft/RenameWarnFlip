using System.Windows;
using WarnFlip.Storage;
using WarnFlip.Themes;

namespace WarnFlip;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // 在 StartupUri 创建窗口之前应用主题，避免开局闪一下浅色
        ThemeService.Apply(SettingsStore.Load().DarkMode);

        base.OnStartup(e);
    }
}
