using System;
using System.IO;
using System.Runtime.InteropServices;

namespace WarnFlip.Sources;

internal static class ExplorerSelectionSource
{
    public static string? GetFirstSelectedPath()
    {
        var shellType = Type.GetTypeFromProgID("Shell.Application");
        if (shellType == null)
        {
            throw new InvalidOperationException("无法加载 Shell.Application。");
        }

        dynamic? shell = null;
        dynamic? windows = null;

        try
        {
            shell = Activator.CreateInstance(shellType);
            if (shell == null)
            {
                throw new InvalidOperationException("无法创建 Shell.Application 实例。");
            }

            windows = shell.Windows();
            int count = windows.Count;

            for (int i = 0; i < count; i++)
            {
                dynamic? window = null;
                try
                {
                    window = windows.Item(i);

                    dynamic? document = window.Document;
                    if (document == null)
                    {
                        continue;
                    }

                    dynamic? selected = document.SelectedItems();
                    if (selected == null || selected.Count == 0)
                    {
                        continue;
                    }

                    dynamic item = selected.Item(0);
                    string path = (string)item.Path;

                    if (!string.IsNullOrEmpty(path)
                        && (File.Exists(path) || Directory.Exists(path)))
                    {
                        return path;
                    }
                }
                catch
                {
                    // 单个窗口出错就跳过，最后统一处理“没找到”
                }
                finally
                {
                    ReleaseComObject(window);
                }
            }

            return null;
        }
        finally
        {
            ReleaseComObject(windows);
            ReleaseComObject(shell);
        }
    }

    private static void ReleaseComObject(object? obj)
    {
        if (obj != null && Marshal.IsComObject(obj))
        {
            try
            {
                Marshal.ReleaseComObject(obj);
            }
            catch
            {
                // 释放失败无所谓
            }
        }
    }
}