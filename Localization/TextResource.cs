using System.Collections.Generic;
using System.IO;
using WarnFlip.Localization;

namespace WarnFlip.Localization;

/// <summary>
/// 长段正文的读取（说明页、关于页）。
///
/// 正文放在 <c>Resources/{folder}/{culture}.txt</c>：纯文本可以直接编辑、随便排版，
/// 不必在 JSON 里把每个换行转义成 \n。
///
/// 查找顺序：当前语言 → 兜底语言 → 调用方给的占位文案。
/// </summary>
internal static class TextResource
{
    public static string Load(string folder, string placeholderKey)
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "Resources", folder);

        foreach (var culture in Candidates())
        {
            var path = Path.Combine(directory, culture + ".txt");

            try
            {
                if (File.Exists(path))
                {
                    var text = File.ReadAllText(path);
                    if (!string.IsNullOrWhiteSpace(text))
                        return text;
                }
            }
            catch
            {
                // 读不出来就继续找下一个候选
            }
        }

        return LocalizationService.Get(placeholderKey);
    }

    private static IEnumerable<string> Candidates()
    {
        var current = LocalizationService.CurrentCulture;
        if (!string.IsNullOrEmpty(current))
            yield return current;

        var fallback = LocalizationService.DefaultCulture;
        if (!string.IsNullOrEmpty(fallback) && fallback != current)
            yield return fallback;
    }
}
