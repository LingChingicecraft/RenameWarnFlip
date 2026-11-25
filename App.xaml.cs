using System.Windows;
using WarnFlip.Localization;
using WarnFlip.Platform;
using WarnFlip.Storage;
using WarnFlip.Themes;

namespace WarnFlip;

public partial class App : Application
{
    private SingleInstance? _singleInstance;

    protected override void OnStartup(StartupEventArgs e)
    {
        _singleInstance = new SingleInstance();

        // 第二个实例：请求第一个实例到前台，然后自己退出，不创建任何窗口
        if (!_singleInstance.IsFirstInstance)
        {
            _singleInstance.NotifyExisting();
            _singleInstance.Dispose();
            _singleInstance = null;
            Shutdown();
            return;
        }

        var settings = SettingsStore.Load();

        // 都在 StartupUri 创建窗口之前应用，避免开局闪一下默认外观
        ThemeService.Apply(settings.DarkMode);
        LocalizationService.Apply(settings.Language);

        base.OnStartup(e);

        if (MainWindow is MainWindow main)
            _singleInstance.StartListening(main.ActivateFromSecondInstance);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _singleInstance?.Dispose();
        _singleInstance = null;

        base.OnExit(e);
    }
}
