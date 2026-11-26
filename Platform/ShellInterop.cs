using System.Runtime.InteropServices;

namespace WarnFlip.Platform;

/// <summary>
/// 与 Shell / 窗口相关的 Win32 调用。
/// 这里用到的全是 1995–1998 年就存在、至今语义未变的接口——
/// 它们和 Explorer 的兼容契约绑在一起，不会因为 Windows 升级而改变行为。
/// </summary>
internal static class ShellInterop
{
    // ============ 前台窗口 ============

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    /// <summary>当前前台窗口句柄。用于在多个资源管理器窗口中挑出「用户刚刚在看的那个」。</summary>
    public static IntPtr ForegroundWindow => GetForegroundWindow();

    // ============ 窗口类名 ============

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder name, int maxCount);

    /// <summary>
    /// 前台窗口是不是一个资源管理器文件窗口。
    ///
    /// 用类名判断而不是进程名：开进程取名字要提权、要处理进程退出的竞态，
    /// 而这两个类名从 Windows 95 用到现在没变过，正好落在这个项目的兼容契约定理上。
    /// </summary>
    public static bool IsExplorerWindow(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
            return false;

        var name = new System.Text.StringBuilder(64);
        if (GetClassName(hwnd, name, name.Capacity) == 0)
            return false;

        var value = name.ToString();
        return value == "CabinetWClass" || value == "ExploreWClass";
    }

    // ============ 前台权限 ============

    private const uint AsfwAny = 0xFFFFFFFF;

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool AllowSetForegroundWindow(uint processId);

    /// <summary>把窗口拉到前台。被系统拦住时返回 false，不抛异常。</summary>
    public static bool ForceForeground(IntPtr hwnd) =>
        hwnd != IntPtr.Zero && SetForegroundWindow(hwnd);

    /// <summary>
    /// 第二个实例启动时调用：把「允许设置前台窗口」的权限转交给任意进程，
    /// 这样第一个实例才拉得动自己。
    /// </summary>
    public static void AllowSetForegroundWindowToAnyone() =>
        AllowSetForegroundWindow(AsfwAny);

    // ============ 标题栏配色 ============

    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaUseImmersiveDarkModeBefore20H1 = 19;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    /// <summary>
    /// 让系统绘制的标题栏跟随应用主题。
    /// Win10 20H1 之前属性号是 19，之后是 20——先试 20，失败再退回 19。
    /// 系统不支持时静默跳过，标题栏保持默认配色。
    /// </summary>
    public static void SetDarkTitleBar(IntPtr hwnd, bool dark)
    {
        if (hwnd == IntPtr.Zero)
            return;

        try
        {
            var value = dark ? 1 : 0;

            var result = DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref value, sizeof(int));
            if (result != 0)
                DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkModeBefore20H1, ref value, sizeof(int));
        }
        catch
        {
            // dwmapi 不可用（极旧系统）或调用被拒：保持默认标题栏即可
        }
    }

    // ============ Shell 变更通知 ============

    private const int SHCNE_CREATE = 0x00000002;
    private const int SHCNE_RENAMEITEM = 0x00000001;
    private const int SHCNE_RENAMEFOLDER = 0x00000008;
    private const uint SHCNF_PATHW = 0x0005;

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern void SHChangeNotify(int eventId, uint flags, string? item1, string? item2);

    /// <summary>
    /// 重命名成功后通知 Shell。
    /// 不通知的话，资源管理器会继续显示旧名字，用户会以为操作失败。
    /// </summary>
    public static void NotifyRenamed(string oldPath, string newPath, bool isDirectory) =>
        SHChangeNotify(
            isDirectory ? SHCNE_RENAMEFOLDER : SHCNE_RENAMEITEM,
            SHCNF_PATHW,
            oldPath,
            newPath);

    /// <summary>新建成功后通知 Shell。</summary>
    public static void NotifyCreated(string path) =>
        SHChangeNotify(SHCNE_CREATE, SHCNF_PATHW, path, null);
}
