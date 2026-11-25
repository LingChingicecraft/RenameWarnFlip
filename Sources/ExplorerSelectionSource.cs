using System;
using System.IO;
using System.Runtime.InteropServices;
using WarnFlip.Platform;

namespace WarnFlip.Sources;

/// <summary>
/// 从资源管理器取当前选中项。
///
/// 路径的唯一来源是 Shell COM 的 <c>Document.SelectedItems()[0].Path</c>——
/// 它直接给文件系统真实全路径，不需要任何重建。
/// 不使用 UI Automation：它只能给「显示名」，必须靠地址栏或窗口标题反推目录再拼路径，
/// 在默认隐藏扩展名的系统上必败；且它的失败是沉默的（详见 D-004）。
/// </summary>
internal static class ExplorerSelectionSource
{
    /// <summary>
    /// 缓存的 Shell.Application 实例。
    /// 轮询下每秒要读 1–10 次，而 COM 激活是这里最贵的一步——不能每 tick 重建。
    /// 失效（例如 explorer.exe 重启）时由 GetSelection 丢掉重试。
    /// </summary>
    private static object? _shell;

    /// <summary>读取当前选中项。优先前台窗口，其余窗口只作兜底。</summary>
    public static SelectionResult GetSelection()
    {
        var first = TryGetSelection();

        // 只有「读失败」才视为缓存失效。NoSelection 是正常结果，不能因此重建。
        if (first is not SelectionResult.ReadFailed)
            return first;

        DropShell();
        return TryGetSelection();
    }

    private static SelectionResult TryGetSelection()
    {
        dynamic? windows = null;

        try
        {
            dynamic shell = GetShell();
            windows = shell.Windows();
            int windowCount = windows.Count;
            if (windowCount == 0)
                return new SelectionResult.NoSelection();

            var foreground = ShellInterop.ForegroundWindow;
            SelectionResult.Found? fallbackFound = null;
            string? failure = null;

            for (int i = 0; i < windowCount; i++)
            {
                dynamic? window = null;
                try
                {
                    window = windows.Item(i);
                    if (window is null || !IsExplorerWindow(window))
                        continue;

                    var result = ReadWindow(window);

                    // 前台窗口的选中项才是用户「刚刚」选的那个；
                    // 后台窗口的残留选中只作兜底，否则可能改错文件。
                    if (result is SelectionResult.Found found)
                    {
                        if (IsForeground(window, foreground))
                            return found;

                        fallbackFound ??= found;
                    }
                    else if (result is SelectionResult.ReadFailed failed)
                    {
                        failure ??= failed.Reason;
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

            if (fallbackFound is not null)
                return fallbackFound;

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

    // ============ Shell 实例缓存 ============

    private static object GetShell()
    {
        if (_shell is not null)
            return _shell;

        var shellType = Type.GetTypeFromProgID("Shell.Application")
            ?? throw new InvalidOperationException("无法加载 Shell.Application。");

        _shell = Activator.CreateInstance(shellType)
                 ?? throw new InvalidOperationException("无法创建 Shell.Application 实例。");

        return _shell;
    }

    private static void DropShell()
    {
        ReleaseComObject(_shell);
        _shell = null;
    }

    // ============ 单窗口读取 ============

    private static SelectionResult ReadWindow(dynamic window)
    {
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

    // ============ 辅助 ============

    /// <summary>
    /// 只认真正的资源管理器窗口。其他 Shell 窗口（IE 宿主、第三方应用）一律跳过。
    /// 拿不到 FullName 时不排除，避免把正常窗口误杀。
    /// </summary>
    private static bool IsExplorerWindow(dynamic window)
    {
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

    private static bool IsForeground(dynamic window, IntPtr foreground)
    {
        if (foreground == IntPtr.Zero)
            return false;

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
