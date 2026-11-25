namespace WarnFlip.Core;

/// <summary>
/// 把后缀标签应用到当前名字。纯字符串运算，不做 IO、不碰 UI。
///
/// 规则是「替换尾缀」，不是「追加」：
///   - 输入框为空 → 标签文本就是整个名字（所以 .gitignore 能整名成立）
///   - 输入框非空 → 从最后一个点处截断（且该点不在首位），再拼上标签
///   - Main.xaml.cs + .cs → Main.xaml.cs（不变，无害）
///
/// 这条语义不是偏好，是被「点错了再点一下就纠正」倒推出来的：
///   Main.md 再点 .cs 必须是 Main.cs，不能是 Main.md.cs。
///
/// 不要改用 Path.GetFileNameWithoutExtension()：
///   它把 .gitignore 当成完整主名，会拼出 .gitignore.gitignore。
/// </summary>
internal static class FileNameComposer
{
    public static string Apply(string? current, string suffix)
    {
        if (string.IsNullOrEmpty(suffix))
            return current ?? string.Empty;

        if (string.IsNullOrEmpty(current))
            return suffix;

        var lastDot = current.LastIndexOf('.');
        if (lastDot > 0)
            return string.Concat(current.AsSpan(0, lastDot), suffix);

        return current + suffix;
    }
}
