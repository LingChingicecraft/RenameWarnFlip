using System.Windows;
using WarnFlip.Localization;
using WarnFlip.Storage;
using WarnFlip.Themes;

namespace WarnFlip;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        var settings = SettingsStore.Load();

        // 都在 StartupUri 创建窗口之前应用，避免开局闪一下默认外观
        ThemeService.Apply(settings.DarkMode);
        LocalizationService.Apply(settings.Language);

        base.OnStartup(e);
    }
}
