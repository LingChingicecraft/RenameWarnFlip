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
