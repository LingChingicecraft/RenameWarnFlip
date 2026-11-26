using System.Windows;
using WarnFlip.Localization;
using WarnFlip.Platform;
using WarnFlip.Storage;
using WarnFlip.Themes;
using WarnFlip.Views;

// 命名空间是 WarnFlip，不是产品名 RenameWarnFlip。
// 命名空间只在源码里出现；用户看到的程序名来自 csproj 的 AssemblyName。
// 两者刻意分开：产品改名不该引起一次全仓库的 using 重写。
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

        // 程序目录只读时先问用户：设置与日志都存不下来，
        // 与其让用户以为「保存了」却每次都丢，不如开始就说清楚
        if (!WritePermission.IsWritable(AppContext.BaseDirectory))
        {
            LogService.Error("Startup", "Program directory is not writable.");

            // 默认的 OnLastWindowClose 会把「关闭这个弹窗」当成「最后一个窗口关掉了」，
            // 于是用户点「仍然使用」反而直接退出。这里临时改成显式退出。
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            if (!ReadOnlyModeWindow.Ask())
            {
                Shutdown();
                return;
            }
        }

        base.OnStartup(e);

        // 主窗口已经建好，恢复成「关掉最后一个窗口就退出」
        ShutdownMode = ShutdownMode.OnLastWindowClose;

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
