using System;
using System.IO;
using System.Runtime.InteropServices;
using WarnFlip.Localization;
using WarnFlip.Platform;

namespace WarnFlip.Sources;

/// <summary>
/// 从资源管理器取当前选中项。
///
/// 路径的唯一来源是 Shell COM 的 <c>Document.SelectedItems()[0].Path</c>——
/// 它直接给文件系统真实全路径，不需要任何重建。
/// 不使用 UI Automation：它只能给「显示名」，必须靠地址栏或窗口标题反推目录再拼路径，
/// 在默认隐藏扩展名的系统上必败；且它的失败是沉默的（详见 D-004）。
///
/// 性能：轮询下每秒要读 1–10 次，所以这里做两级缓存——
///   1. Shell.Application 实例（COM 激活最贵）
///   2. 最近定位到的资源管理器窗口（枚举 ShellWindows + 取 Document 次贵）
/// 只有「前台窗口变了」才重新枚举；用户在同一窗口里改选中项时只读它的 SelectedItems。
/// </summary>
internal static class ExplorerSelectionSource
{
    private static object? _shell;

    private static object? _cachedWindow;
    private static IntPtr _cachedForeground;
    private static bool _hasCachedWindow;

    /// <summary>读取当前选中项。优先前台窗口，其余窗口只作兜底。</summary>
    public static SelectionResult GetSelection()
    {
        var foreground = ShellInterop.ForegroundWindow;


        // 前台不是资源管理器（点回本程序、切到记事本、桌面）——这只说明用户暂时没在看资源管理器，
        // 不代表他的选中变了。继续读「上一次那个资源管理器窗口」的实时选中项。
        //
        // 缓存里存的是窗口对象而不是路径，所以读到的是那个窗口此刻的选中，
        // 不会因为缓存而给出过期结果。
        if (!ShellInterop.IsExplorerWindow(foreground))
            return ReadLastExplorerWindow();

        var cached = TryReadCached(foreground);
        if (cached is not null)
            return cached;

        var result = Enumerate(foreground);

        // 只有「读失败」才视为缓存失效（例如 explorer.exe 重启），丢弃后重试一次。
        // NoSelection 是正常结果，不触发重建。
        if (result is SelectionResult.ReadFailed)
        {
            DropShell();
            result = Enumerate(foreground);
        }

        return result;
    }

    /// <summary>
    /// 前台不在资源管理器时，读上一次记住的那个窗口。
    /// 没有缓存就是「不知道」——不拿任意一个后台窗口的选中项顶替。
    /// </summary>
    private static SelectionResult ReadLastExplorerWindow()
    {
        if (!_hasCachedWindow || _cachedWindow is null)
            return new SelectionResult.NoSelection();

        var result = ReadWindow(_cachedWindow);

        if (result is SelectionResult.ReadFailed)
        {
            DropCache();
            return new SelectionResult.NoSelection();
        }

        return result;
    }

    // ============ 缓存快路径 ============

    private static SelectionResult? TryReadCached(IntPtr foreground)
    {
        if (!_hasCachedWindow || _cachedWindow is null)
            return null;

        // 前台窗口换了，说明用户换了窗口，缓存不再代表「他正在看的那个」
        if (foreground != _cachedForeground)
            return null;

        var result = ReadWindow(_cachedWindow);
        if (result is SelectionResult.ReadFailed)
        {
            DropCache();
            return null;
        }

        return result;
    }

    // ============ 全量枚举 ============

    private static SelectionResult Enumerate(IntPtr foreground)
    {
        dynamic? windows = null;

        try
        {
            dynamic shell = GetShell();
            windows = shell.Windows();
            int windowCount = windows.Count;

            if (windowCount == 0)
            {
                DropCache();
                return new SelectionResult.NoSelection();
            }

            object? fallbackWindow = null;
            SelectionResult.Found? fallbackFound = null;
            string? failure = null;

            for (int i = 0; i < windowCount; i++)
            {
                object? window = null;

                try
                {
                    window = windows.Item(i);
                    if (window is null || !IsExplorerWindow(window))
                        continue;

                    // 前台窗口是权威的：它有选中就是它；它没选中就是「没选中」。
                    // 不能拿后台窗口的选中项顶替——那会改到用户根本没在看的文件。
                    if (IsForeground(window, foreground))
                    {
                        var foregroundResult = ReadWindow(window);

                        if (foregroundResult is SelectionResult.ReadFailed fgFailed)
                        {
                            failure ??= fgFailed.Reason;
                            continue;
                        }

                        Cache(window, foreground);
                        window = null; // 交给缓存持有，finally 不再释放
                        ReleaseComObject(fallbackWindow);
                        return foregroundResult;
                    }

                    // 没有前台匹配时，记住第一个有选中项的窗口作兜底
                    if (fallbackFound is null && ReadWindow(window) is SelectionResult.Found found)
                    {
                        fallbackWindow = window;
                        fallbackFound = found;
                        window = null; // 留作兜底缓存候选
                    }
                }
                catch (Exception ex)
                {
                    // 单个窗口出错就跳过，不影响其他窗口
                    failure ??= ex.Message;
                }
                finally
                {
                    ReleaseComObject(window);
                }
            }

            if (fallbackFound is not null && fallbackWindow is not null)
            {
                Cache(fallbackWindow, foreground);
                return fallbackFound;
            }

            DropCache();

            if (failure is not null)
                return new SelectionResult.ReadFailed(failure);

            return new SelectionResult.NoSelection();
        }
        catch (Exception ex)
        {
            return new SelectionResult.ReadFailed(ex.Message);
        }
        finally
        {
            // 只释放每次新建的枚举对象；主实例由 GetShell 缓存，生命周期跟随进程
            ReleaseComObject(windows);
        }
    }

    // ============ 单窗口读取 ============

    private static SelectionResult ReadWindow(object rawWindow)
    {
        dynamic window = rawWindow;
        dynamic? document = null;
        dynamic? selected = null;

        try
        {
            document = window.Document;
            if (document is null)
                return new SelectionResult.NoSelection();

            selected = document.SelectedItems();
            if (selected is null)
                return new SelectionResult.NoSelection();

            int count = selected.Count;
            if (count == 0)
                return new SelectionResult.NoSelection();

            dynamic item = selected.Item(0);
            string? path = item.Path;

            if (string.IsNullOrEmpty(path))
                return new SelectionResult.NoSelection();

            // 虚拟项（此电脑、回收站、搜索结果）拿不到真实文件系统路径
            if (!File.Exists(path) && !Directory.Exists(path))
                return new SelectionResult.NoSelection();

            return new SelectionResult.Found(path, count);
        }
        catch (Exception ex)
        {
            return new SelectionResult.ReadFailed(ex.Message);
        }
        finally
        {
            ReleaseComObject(selected);
            ReleaseComObject(document);
        }
    }

    // ============ 缓存管理 ============

    private static void Cache(object window, IntPtr foreground)
    {
        if (!ReferenceEquals(_cachedWindow, window))
        {
            ReleaseComObject(_cachedWindow);
            _cachedWindow = window;
        }

        _cachedForeground = foreground;
        _hasCachedWindow = true;
    }

    private static void DropCache()
    {
        ReleaseComObject(_cachedWindow);
        _cachedWindow = null;
        _cachedForeground = IntPtr.Zero;
        _hasCachedWindow = false;
    }

    // ============ Shell 实例缓存 ============

    private static object GetShell()
    {
        if (_shell is not null)
            return _shell;

        var shellType = Type.GetTypeFromProgID("Shell.Application")
            ?? throw new InvalidOperationException(LocalizationService.Get("ShellLoadFailed"));

        _shell = Activator.CreateInstance(shellType)
                 ?? throw new InvalidOperationException(LocalizationService.Get("ShellCreateFailed"));

        return _shell;
    }

    private static void DropShell()
    {
        // 窗口对象依赖 shell 实例，一起丢
        DropCache();
        ReleaseComObject(_shell);
        _shell = null;
    }

    // ============ 辅助 ============

    /// <summary>
    /// 只认真正的资源管理器窗口。其他 Shell 窗口（IE 宿主、第三方应用）一律跳过。
    /// 拿不到 FullName 时不排除，避免把正常窗口误杀。
    /// </summary>
    private static bool IsExplorerWindow(object rawWindow)
    {
        dynamic window = rawWindow;

        try
        {
            string? fullName = window.FullName;
            if (string.IsNullOrEmpty(fullName))
                return true;

            return fullName.EndsWith("explorer.exe", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return true;
        }
    }

    private static bool IsForeground(object rawWindow, IntPtr foreground)
    {
        if (foreground == IntPtr.Zero)
            return false;

        dynamic window = rawWindow;

        try
        {
            return new IntPtr(Convert.ToInt64(window.HWnd)) == foreground;
        }
        catch
        {
            return false;
        }
    }

    private static void ReleaseComObject(object? obj)
    {
        if (obj is not null && Marshal.IsComObject(obj))
        {
            try
            {
                Marshal.ReleaseComObject(obj);
            }
            catch
            {
                // 释放失败无所谓，不影响功能
            }
        }
    }
}
