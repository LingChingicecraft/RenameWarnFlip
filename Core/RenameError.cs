using System.IO;

namespace WarnFlip.Core;

/// <summary>
/// 面向用户的失败分类。
/// 只回答「是哪一类失败」，不回答「谁造成的」——占用进程诊断按 D-001 不做。
/// ReadOnly / HiddenOrSystem / ReparsePoint 属于属性提示（规范 §3.6），
/// 由后续的提交前检查产生，当前不会从异常里分类出来。
/// </summary>
internal enum RenameError
{
    None = 0,
    SharingViolation,
    TargetExists,
    AccessDenied,
    InvalidName,
    PathTooLong,
    NetworkUnavailable,
    DiskFull,
    ReadOnly,
    HiddenOrSystem,
    ReparsePoint,
    SourceMissing,
    Unknown
}

/// <summary>
/// 把 .NET 异常翻译成分类。纯函数、无 IO，是全项目最适合写单测的一段。
/// </summary>
internal static class RenameErrorClassifier
{
    // HResult 常量。ERROR_* 的低 16 位是 Win32 错误码，高位固定 0x8007。
    private const int SharingViolation = unchecked((int)0x80070020); // ERROR_SHARING_VIOLATION
    private const int LockViolation = unchecked((int)0x80070021);    // ERROR_LOCK_VIOLATION
    private const int AlreadyExists = unchecked((int)0x800700B7);    // ERROR_ALREADY_EXISTS
    private const int FileExists = unchecked((int)0x80070050);       // ERROR_FILE_EXISTS
    private const int DiskFull = unchecked((int)0x80070070);         // ERROR_DISK_FULL
    private const int HandleDiskFull = unchecked((int)0x80070027);   // ERROR_HANDLE_DISK_FULL
    private const int FileNotFound = unchecked((int)0x80070002);     // ERROR_FILE_NOT_FOUND
    private const int PathNotFound = unchecked((int)0x80070003);     // ERROR_PATH_NOT_FOUND
    private const int BadNetPath = unchecked((int)0x80070035);       // ERROR_BAD_NETPATH
    private const int NetNameDeleted = unchecked((int)0x80070040);   // ERROR_NETNAME_DELETED
    private const int DevNotExist = unchecked((int)0x800700CE);      // ERROR_DEV_NOT_EXIST
    private const int AccessDenied = unchecked((int)0x80070005);     // ERROR_ACCESS_DENIED

    public static RenameError Classify(Exception ex) => ex switch
    {
        UnauthorizedAccessException => RenameError.AccessDenied,
        PathTooLongException => RenameError.PathTooLong,
        IOException io => ClassifyIOException(io),
        ArgumentException => RenameError.InvalidName,
        NotSupportedException => RenameError.InvalidName,
        _ => RenameError.Unknown
    };

    private static RenameError ClassifyIOException(IOException io) => io.HResult switch
    {
        SharingViolation or LockViolation => RenameError.SharingViolation,
        AlreadyExists or FileExists => RenameError.TargetExists,
        DiskFull or HandleDiskFull => RenameError.DiskFull,
        FileNotFound or PathNotFound => RenameError.SourceMissing,
        BadNetPath or NetNameDeleted or DevNotExist => RenameError.NetworkUnavailable,
        AccessDenied => RenameError.AccessDenied,
        _ => RenameError.Unknown
    };
}

/// <summary>
/// 用户可见错误文案的唯一出口（规范 §3.7 第 6 条）。
/// 接入 i18n 时只替换这一个方法的实现，所有调用方不动。
/// </summary>
internal static class RenameMessages
{
    public static string For(RenameError error) => error switch
    {
        RenameError.None => string.Empty,
        RenameError.SharingViolation => "文件正被其他程序占用。请关闭相关程序后重试。",
        RenameError.TargetExists => "目标名字已被占用。请换一个名字。",
        RenameError.AccessDenied => "权限不足。请尝试以管理员身份运行，或换一个目录。",
        RenameError.InvalidName => "名字不合法。",
        RenameError.PathTooLong => "路径过长。请缩短路径或文件名。",
        RenameError.NetworkUnavailable => "网络路径不可用。请检查连接。",
        RenameError.DiskFull => "磁盘空间不足。",
        RenameError.ReadOnly => "文件为只读。",
        RenameError.HiddenOrSystem => "这是隐藏或系统文件。",
        RenameError.ReparsePoint => "这是一个符号链接，重命名可能影响链接目标。",
        RenameError.SourceMissing => "找不到源文件或文件夹，它可能已被移动或删除。",
        _ => "操作失败。请重试。"
    };
}
