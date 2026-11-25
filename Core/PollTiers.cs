namespace WarnFlip.Core;

/// <summary>
/// 轮询周期的四挡。
/// 挡位值集中在这里，设置窗口与主窗口都从这里取，避免两处各写一份数字。
/// </summary>
internal static class PollTiers
{
    public const int Default = 250;

    /// <summary>由快到慢。顺序即界面显示顺序。</summary>
    public static readonly int[] Values = { 100, 250, 500, 1000 };

    /// <summary>挡位的中文标签。i18n 接入后由文案层提供，届时替换此方法。</summary>
    public static string LabelFor(int ms) => ms switch
    {
        100 => "即时",
        250 => "推荐（平衡）",
        500 => "省电",
        1000 => "极省电",
        _ => "推荐（平衡）"
    };

    /// <summary>把任意值夹到最近的合法挡位。损坏的配置不应静默回落成默认值。</summary>
    public static int Normalize(int ms)
    {
        var nearest = Values[0];
        var minDistance = int.MaxValue;

        foreach (var value in Values)
        {
            var distance = Math.Abs(value - ms);
            if (distance < minDistance)
            {
                minDistance = distance;
                nearest = value;
            }
        }

        return nearest;
    }
}
