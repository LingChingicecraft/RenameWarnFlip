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
        // 未捕获异常先进日志再让程序退出，否则什么都没留下
        DispatcherUnhandledException += (_, args) => LogService.Error("Unhandled", args.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception exception)
                LogService.Error("Unhandled", exception);
            else
                LogService.Error("Unhandled", args.ExceptionObject?.ToString() ?? "unknown");
        };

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

        // 建日志目录并清理过期文件；目录不可写时静默跳过
        LogService.Initialize();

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
