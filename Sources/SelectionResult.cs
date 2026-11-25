namespace WarnFlip.Sources;

/// <summary>
/// 选中项读取的结果，三态。
///
/// 为什么不用 <c>string?</c>：<c>null</c> 会把「用户确实没选」和「读不出来」
/// 压成同一个值，那正是最难定位的一类问题（规范 §3.2）。
/// </summary>
internal abstract record SelectionResult
{
    private SelectionResult() { }

    /// <summary>读到了：真实文件系统全路径，以及本次选中了几个。</summary>
    public sealed record Found(string Path, int Count) : SelectionResult;

    /// <summary>资源管理器开着，但当前没有选中任何文件或文件夹。</summary>
    public sealed record NoSelection : SelectionResult;

    /// <summary>读取过程本身失败（COM 不可用、权限、窗口异常等）。</summary>
    public sealed record ReadFailed(string Reason) : SelectionResult;
}
