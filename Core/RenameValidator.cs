using System.IO;
using WarnFlip.Localization;

namespace WarnFlip.Core;

/// <summary>一次名字校验的结果。失败时 Detail 是给用户看的具体原因。</summary>
internal readonly record struct NameValidation(RenameError Error, string? Detail)
{
    public bool IsValid => Error == RenameError.None;

    public string Message => IsValid ? string.Empty : Detail ?? RenameMessages.For(Error);
}

/// <summary>
/// 文件名校验。纯字符串函数，不碰 IO。
/// 重命名与新建共用同一份——两边各写一套迟早会分叉。
/// </summary>
internal static class RenameValidator
{
    private const int MaxNameLength = 255;

    /// <summary>
    /// 系统保留名（CON、PRN、NUL…）。必须用 OrdinalIgnoreCase：
    /// 保留名判定本身不分大小写，而 Ordinal 比较不受用户区域性影响——
    /// 若改用 ToLower() 后比较，土耳其语区域性下 "CON" 仍对，但 "INI"、"ICO" 这类会被折错。
    /// </summary>
    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
    };

    /// <summary>
    /// 校验一个「文件名」（不含目录、不含路径分隔符）。
    /// 通过则保证 Path.Combine(dir, name) 一定落在 dir 里面——
    /// 也就是不允许把「改名」偷换成「移动到别处」。
    /// </summary>
    public static NameValidation Validate(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Invalid(LocalizationService.Get("NameEmpty"));

        if (name.Length > MaxNameLength)
            return Invalid(string.Format(LocalizationService.Get("NameTooLong"), MaxNameLength));

        // 先拦分隔符，只为给出更准确的提示；
        // 它们本来也在 GetInvalidFileNameChars() 里。
        if (name.IndexOf(Path.DirectorySeparatorChar) >= 0
            || name.IndexOf(Path.AltDirectorySeparatorChar) >= 0)
            return Invalid(LocalizationService.Get("NameSeparator"));

        var badIndex = name.IndexOfAny(Path.GetInvalidFileNameChars());
        if (badIndex >= 0)
            return Invalid(string.Format(LocalizationService.Get("NameInvalidChar"), name[badIndex]));

        if (name[^1] == ' ' || name[^1] == '.')
            return Invalid(LocalizationService.Get("NameTrailingDotOrSpace"));

        var stem = name.Split('.')[0];
        if (ReservedNames.Contains(stem))
            return Invalid(string.Format(LocalizationService.Get("NameReserved"), stem));

        return new NameValidation(RenameError.None, null);
    }

    private static NameValidation Invalid(string detail) =>
        new(RenameError.InvalidName, detail);
}
