using System.IO;
using WarnFlip.Localization;

// WarnFlip 是命名空间前缀，不是产品名；产品名 RenameWarnFlip 由 csproj 的 AssemblyName 决定。
// 所以这里改名时只需要改工程文件，不需要动任何 using。
namespace WarnFlip.Core;

/// <summary>
/// 一次重命名的结果。
/// 失败不抛异常：异常在 Core 内部被分类成人话，调用方只消费结果。
/// Cause 保留原始异常，只供日志使用——面向用户的文案已经由分类器给过了。
/// </summary>
internal sealed record RenameOutcome(
    RenameError Error,
    string Message,
    string? NewPath,
    bool Changed,
    Exception? Cause = null)
{
    public bool Success => Error == RenameError.None;

    public static RenameOutcome Ok(string newPath) =>
        new(RenameError.None, LocalizationService.Get("StatusRenamed"), newPath, true);

    public static RenameOutcome Unchanged(string path) =>
        new(RenameError.None, LocalizationService.Get("RenameUnchanged"), path, false);

    public static RenameOutcome Fail(RenameError error, string message, Exception? cause = null) =>
        new(error, message, null, false, cause);
}

/// <summary>
/// 文件系统写操作的唯一收口。所有改名都必须经过这里。
/// </summary>
internal static class RenameService
{
    /// <summary>
    /// 把 oldPath 改名为同目录下的 newName（newName 是纯文件名，不含目录）。
    /// 目录推导与名字校验都在这里完成，调用方不必重复。
    /// </summary>
    public static RenameOutcome Rename(string oldPath, string newName)
    {
        var validation = RenameValidator.Validate(newName);
        if (!validation.IsValid)
            return RenameOutcome.Fail(validation.Error, validation.Message);

        var dir = Path.GetDirectoryName(oldPath);
        if (string.IsNullOrEmpty(dir))
            return RenameOutcome.Fail(RenameError.Unknown, LocalizationService.Get("DirUnresolved"));

        // 校验器已保证 newName 不含分隔符，Combine 不会逃出 dir
        var newPath = Path.Combine(dir, newName);

        // 完全同名：不是错误，但没有动作。
        // 用 Ordinal 比较，这样 readme.md → README.md 仍然会走真正的大小写改名。
        if (string.Equals(oldPath, newPath, StringComparison.Ordinal))
            return RenameOutcome.Unchanged(oldPath);

        try
        {
            Move(oldPath, newPath);
            return RenameOutcome.Ok(newPath);
        }
        catch (Exception ex)
        {
            var error = RenameErrorClassifier.Classify(ex);
            return RenameOutcome.Fail(error, RenameMessages.For(error), ex);
        }
    }

    private static void Move(string oldPath, string newPath)
    {
        if (Directory.Exists(oldPath))
        {
            if (IsCaseOnlyChange(oldPath, newPath))
                MoveDirectoryViaTemp(oldPath, newPath);
            else
                Directory.Move(oldPath, newPath);
            return;
        }

        if (File.Exists(oldPath))
        {
            if (IsCaseOnlyChange(oldPath, newPath))
                MoveFileViaTemp(oldPath, newPath);
            else
                File.Move(oldPath, newPath);
            return;
        }

        // 开发期消息，不会展示给用户：分类器会把它翻成 SourceMissing 的本地化文案
        throw new FileNotFoundException("Source not found.", oldPath);
    }

    /// <summary>
    /// Windows 把纯大小写差异视为「同一个名字」，直接 Move 会报已存在，
    /// 必须经一个临时名中转两步。
    ///
    /// 两次比较都必须是 Ordinal 系列，不能用 ToLower/ToUpper 代替：
    /// 土耳其语区域性下 "I".ToLower() 得到的是 "ı"（无点），".ICO" 会被折成 ".ıco"，
    /// 于是「只改大小写」会被误判成「改了名字」，走错分支。
    /// 用户用不用土耳其语界面无关——只要他的 Windows 区域性设成 tr-TR，这段代码就会在 tr-TR 下跑。
    /// </summary>
    private static bool IsCaseOnlyChange(string oldPath, string newPath) =>
        !string.Equals(oldPath, newPath, StringComparison.Ordinal)
        && string.Equals(oldPath, newPath, StringComparison.OrdinalIgnoreCase);

    private static string TempPathFor(string path, bool isDirectory)
    {
        var dir = Path.GetDirectoryName(path)
                  ?? throw new InvalidOperationException(LocalizationService.Get("DirUnresolved"));
        var name = ".warnflip-" + Guid.NewGuid().ToString("N");
        if (!isDirectory) name += Path.GetExtension(path);
        return Path.Combine(dir, name);
    }

    private static void MoveFileViaTemp(string oldPath, string newPath)
    {
        var temp = TempPathFor(oldPath, isDirectory: false);
        File.Move(oldPath, temp);
        try
        {
            File.Move(temp, newPath);
        }
        catch
        {
            TryRollback(() => File.Move(temp, oldPath));
            throw;
        }
    }

    private static void MoveDirectoryViaTemp(string oldPath, string newPath)
    {
        var temp = TempPathFor(oldPath, isDirectory: true);
        Directory.Move(oldPath, temp);
        try
        {
            Directory.Move(temp, newPath);
        }
        catch
        {
            TryRollback(() => Directory.Move(temp, oldPath));
            throw;
        }
    }

    private static void TryRollback(Action action)
    {
        // 回滚失败只能放弃：原始异常更重要，用户至少知道改名没成
        try { action(); } catch { }
    }
}
