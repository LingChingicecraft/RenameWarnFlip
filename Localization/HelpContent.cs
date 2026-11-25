using System.IO;

namespace WarnFlip.Localization;

/// <summary>
/// 说明页正文。
///
/// 正文是长段散文，放在 <c>Resources/Help/{culture}.txt</c> 里而不是塞进 JSON——
/// JSON 字符串要把换行全部转义成 \n，改起来很痛苦；纯文本可以随便改、随便排版。
///
/// 找不到当前语言的正文时退到兜底语言，再找不到就显示「内容待补充」。
/// </summary>
internal static class HelpContent
{
    private static readonly string HelpDirectory =
        Path.Combine(AppContext.BaseDirectory, "Resources", "Help");

    public static string Load()
    {
        foreach (var culture in Candidates())
        {
            var path = Path.Combine(HelpDirectory, culture + ".txt");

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

        return LocalizationService.Get("HelpPlaceholder");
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
