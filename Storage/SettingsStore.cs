using System.IO;
using System.Text.Json;

namespace WarnFlip.Storage;

/// <summary>
/// 应用设置。字段随功能增加。
/// 目前只有后缀列表——轮询周期、主题、语言、窗口位置在各自的功能落地时再加。
/// </summary>
internal sealed class AppSettings
{
    /// <summary>常用后缀列表。顺序即显示顺序，启动时不重排。</summary>
    public List<string> Suffixes { get; set; } = new();

    /// <summary>选中项轮询周期（毫秒）。只应是 PollTiers.Values 之一。</summary>
    public int PollIntervalMs { get; set; } = Core.PollTiers.Default;

    /// <summary>深色主题。不跟随系统，由用户手动选择。</summary>
    public bool DarkMode { get; set; }

    /// <summary>界面语言（如 zh-CN / en）。空串表示跟随系统。</summary>
    public string Language { get; set; } = string.Empty;

    // ---- 窗口位置与分栏比例 ----
    // 只存 X / Y / 宽度：窗口是 SizeToContent="Height"，高度由内容决定，
    // 存了也还原不了，索性不存。

    public double WindowX { get; set; }

    public double WindowY { get; set; }

    public double WindowWidth { get; set; }

    /// <summary>右列占「左列 + 右列」的比例。</summary>
    public double RightColumnRatio { get; set; } = 2.0 / 7.0;
}

/// <summary>
/// settings.json 的读写。
///
/// 绿色软件：只写程序目录，不碰系统目录（规范 §12）。
/// 读取失败返回默认值，写入失败静默处理——存储层永远不向 UI 抛异常。
/// </summary>
internal static class SettingsStore
{
    public static string SettingsPath { get; } =
        Path.Combine(AppContext.BaseDirectory, "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static AppSettings Load()
    {
        try
        {
            if (!File.Exists(SettingsPath))
                return new AppSettings();

            var json = File.ReadAllText(SettingsPath);
            return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions)
                   ?? new AppSettings();
        }
        catch
        {
            // 解析失败或 IO 失败 → 返回默认值，不影响启动
            return new AppSettings();
        }
    }

    /// <summary>
    /// 保存设置。
    /// 调用方应先 Load、只改本次改动的字段、再 Save——
    /// 这样以后新增的字段不会被旧版本或本次写入清空。
    /// </summary>
    public static void Save(AppSettings settings)
    {
        try
        {
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(settings, JsonOptions));
        }
        catch
        {
            // 程序目录不可写等情况：静默处理，不影响功能
        }
    }
}
