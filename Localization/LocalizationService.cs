using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;

namespace WarnFlip.Localization;

/// <summary>一个可用语言：代码（对应文件名）、显示名、是否为兜底语言。</summary>
internal sealed record LocaleInfo(string Code, string DisplayName, bool IsDefault);

/// <summary>
/// 界面文案的加载与切换。
///
/// 数据源是 <c>Resources/Locales/*.json</c>（用户可编辑、VSCode 友好），
/// 切换机制与主题相同：把 JSON 转成资源字典挂进 Application，
/// XAML 用 <c>{DynamicResource L_Key}</c> 引用，换字典即整界面刷新。
///
/// 可用语言由 <c>Resources/Locales/languages.json</c> 声明，**不靠枚举目录**：
/// 目录里多出的临时/备份文件不会变成语言，显示顺序也由清单决定，不靠文件名排序。
/// 加一门语言 = 放一个 <c>xx.json</c> + 在清单里加一行，代码不用动。
/// </summary>
internal static class LocalizationService
{
    /// <summary>资源字典里给文案键加的前缀，避免和主题的键（AccentBrush 等）撞名。</summary>
    private const string ResourcePrefix = "L_";

    /// <summary>语言文件里以该前缀开头的键视为注释性元数据，不进入资源字典。</summary>
    private const string MetaPrefix = "_";

    private static readonly string LocaleDirectory =
        Path.Combine(AppContext.BaseDirectory, "Resources", "Locales");

    private static readonly JsonSerializerOptions ManifestOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static ResourceDictionary? _current;
    private static List<LocaleInfo>? _available;
    private static string _declaredDefault = string.Empty;

    /// <summary>当前生效的语言代码。空串表示清单里一个可用语言都没有。</summary>
    public static string CurrentCulture { get; private set; } = string.Empty;

    /// <summary>清单里声明的、且文件确实存在的语言；顺序即界面显示顺序。</summary>
    public static IReadOnlyList<LocaleInfo> Available => _available ??= LoadManifest();

    /// <summary>兜底语言：清单里 <c>default</c> 指定的那个；缺失或文件不存在时取第一个。</summary>
    public static string DefaultCulture
    {
        get
        {
            var available = Available;
            if (available.Count == 0)
                return string.Empty;

            var match = available.FirstOrDefault(
                locale => locale.Code.Equals(_declaredDefault, StringComparison.OrdinalIgnoreCase));

            return match?.Code ?? available[0].Code;
        }
    }

    /// <summary>按当前语言取一句话。供代码后置（状态栏、错误文案）使用。</summary>
    public static string Get(string key)
    {
        if (_current is not null && _current[ResourcePrefix + key] is string text)
            return text;

        // 缺键时退回键名本身：宁可露出一个明显的键名，也不要静默显示空白
        return key;
    }

    public static void Apply(string? culture)
    {
        var app = Application.Current;
        if (app is null)
            return;

        CurrentCulture = Resolve(culture);

        var dictionary = BuildDictionary(CurrentCulture);
        var merged = app.Resources.MergedDictionaries;

        if (_current is not null)
            merged.Remove(_current);

        merged.Add(dictionary);
        _current = dictionary;
    }

    // ============ 语言解析：精确 → 语言前缀 → 兜底 ============

    private static string Resolve(string? culture)
    {
        var available = Available;
        if (available.Count == 0)
            return string.Empty;

        // 空串 = 跟随系统（settings.json 里的默认值就是这个约定）。
        // 注意不能用 ??=：空串不是 null，会在下一步被当成兜底语言。
        if (string.IsNullOrWhiteSpace(culture))
            culture = CultureInfo.CurrentUICulture.Name;

        if (string.IsNullOrWhiteSpace(culture))
            return DefaultCulture;

        var exact = available.FirstOrDefault(
            locale => locale.Code.Equals(culture, StringComparison.OrdinalIgnoreCase));
        if (exact is not null)
            return exact.Code;

        // zh-Hans-CN → zh，这样任意地区变体都能落到同一门语言
        var prefix = culture.Split('-')[0];
        var byPrefix = available.FirstOrDefault(
            locale => locale.Code.Split('-')[0].Equals(prefix, StringComparison.OrdinalIgnoreCase));

        return byPrefix?.Code ?? DefaultCulture;
    }

    // ============ 语言清单 ============

    private static List<LocaleInfo> LoadManifest()
    {
        var available = new List<LocaleInfo>();

        try
        {
            var path = Path.Combine(LocaleDirectory, "languages.json");
            if (!File.Exists(path))
                return available;

            var json = File.ReadAllText(path);
            var manifest = JsonSerializer.Deserialize<LocaleManifest>(json, ManifestOptions);
            if (manifest is null)
                return available;

            _declaredDefault = manifest.Default ?? string.Empty;

            foreach (var entry in manifest.Languages)
            {
                if (string.IsNullOrWhiteSpace(entry.Code))
                    continue;

                // 清单里写了但文件不在：不该出现在界面上
                if (!File.Exists(LocalePath(entry.Code)))
                    continue;

                available.Add(new LocaleInfo(
                    entry.Code,
                    string.IsNullOrWhiteSpace(entry.Name) ? entry.Code : entry.Name,
                    entry.Code.Equals(_declaredDefault, StringComparison.OrdinalIgnoreCase)));
            }
        }
        catch
        {
            // 清单损坏：退化成一个语言都没有，界面显示键名但不会崩
        }

        return available;
    }

    private sealed class LocaleManifest
    {
        /// <summary>兜底语言代码。缺失时取清单第一个。</summary>
        public string? Default { get; set; }

        /// <summary>声明顺序即界面显示顺序，不做二次排序。</summary>
        public List<LocaleEntry> Languages { get; set; } = new();
    }

    private sealed class LocaleEntry
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }

    // ============ 字典构建 ============

    private static ResourceDictionary BuildDictionary(string culture)
    {
        var dictionary = new ResourceDictionary();

        if (string.IsNullOrEmpty(culture))
            return dictionary;

        foreach (var (key, value) in ReadLocale(LocalePath(culture)))
        {
            // 元数据（_note 之类）不进入资源字典
            if (key.StartsWith(MetaPrefix, StringComparison.Ordinal))
                continue;

            dictionary[ResourcePrefix + key] = value;
        }

        return dictionary;
    }

    private static string LocalePath(string culture) =>
        Path.Combine(LocaleDirectory, $"{culture}.json");

    private static Dictionary<string, string> ReadLocale(string path)
    {
        try
        {
            if (!File.Exists(path))
                return new Dictionary<string, string>();

            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json)
                   ?? new Dictionary<string, string>();
        }
        catch
        {
            // 语言文件损坏不应影响启动：退化成「显示键名」，至少不崩
            return new Dictionary<string, string>();
        }
    }
}
