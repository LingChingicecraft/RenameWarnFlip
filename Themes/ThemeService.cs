using System;
using System.Windows;

namespace WarnFlip.Themes;

/// <summary>
/// 主题切换：替换合并字典，控件全部靠 DynamicResource 自动跟随。
///
/// 语言切换将来共用这一条路径——两者本质相同（界面资源整体替换），
/// 各写一套必然出现「半新半旧」。
/// </summary>
internal static class ThemeService
{
    private const string LightSource = "Themes/LightTheme.xaml";
    private const string DarkSource = "Themes/DarkTheme.xaml";

    public static bool IsDark { get; private set; }

    public static void Apply(bool dark)
    {
        var app = Application.Current;
        if (app is null)
            return;

        var merged = app.Resources.MergedDictionaries;

        // 先摘掉已有的主题字典，避免切来切去后堆叠多份
        for (var i = merged.Count - 1; i >= 0; i--)
        {
            if (IsThemeDictionary(merged[i]))
                merged.RemoveAt(i);
        }

        merged.Add(new ResourceDictionary
        {
            Source = new Uri(dark ? DarkSource : LightSource, UriKind.Relative)
        });

        IsDark = dark;
    }

    private static bool IsThemeDictionary(ResourceDictionary dictionary)
    {
        var source = dictionary.Source?.OriginalString;
        if (string.IsNullOrEmpty(source))
            return false;

        return source.EndsWith("LightTheme.xaml", StringComparison.OrdinalIgnoreCase)
               || source.EndsWith("DarkTheme.xaml", StringComparison.OrdinalIgnoreCase);
    }
}
