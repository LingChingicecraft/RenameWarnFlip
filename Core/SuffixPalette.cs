namespace WarnFlip.Core;

/// <summary>
/// 后缀列表的规范化与去重。纯逻辑，不持有列表本身。
/// </summary>
internal static class SuffixPalette
{
    /// <summary>
    /// 把用户输入的后缀条目规范化并校验。
    /// 校验复用 RenameValidator——重命名、新建、后缀条目三者共用同一套名字规则，
    /// 各写一套迟早会分叉。
    ///
    /// 注意：这里会 Trim。与「重命名输入框不 Trim」不同——
    /// 那是用户的文件名本意，这是配置条目的录入，去掉首尾空白是帮忙而不是改写。
    /// </summary>
    public static bool TryNormalize(string? raw, out string normalized, out string error)
    {
        normalized = (raw ?? string.Empty).Trim();

        var validation = RenameValidator.Validate(normalized);
        if (!validation.IsValid)
        {
            error = validation.Message;
            return false;
        }

        error = string.Empty;
        return true;
    }

    /// <summary>
    /// 是否已存在同名条目（不区分大小写，避免出现肉眼看不出区别的两项）。
    ///
    /// OrdinalIgnoreCase 是硬要求：换成 ToLower() 再比，土耳其语区域性下
    /// ".ICO" 会折成 ".ıco"，于是 ".ICO" 与 ".ico" 被判成两项不同的后缀。
    /// </summary>
    public static bool Contains(IEnumerable<string> items, string candidate) =>
        items.Any(item => string.Equals(item, candidate, StringComparison.OrdinalIgnoreCase));
}
