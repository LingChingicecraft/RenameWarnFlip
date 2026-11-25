using System;
using System.Threading;

namespace WarnFlip.Platform;

/// <summary>
/// 单实例。
///
/// 用命名互斥体判定「我是不是第一个」，再用命名事件让第二个实例请求第一个实例
/// 把自己拉到前台——不做窗口标题匹配，那东西会随语言和选中状态变化。
///
/// 第二个实例在发信号之前调用 AllowSetForegroundWindow，把前台权限转交给
/// 第一个实例；否则 Windows 会拦住第一个实例的 SetForegroundWindow。
/// </summary>
internal sealed class SingleInstance : IDisposable
{
    private const string MutexName = @"Local\RenameWarnFlip.Instance";
    private const string ActivateEventName = @"Local\RenameWarnFlip.Activate";

    private readonly Mutex _mutex;
    private readonly EventWaitHandle? _activateEvent;
    private Thread? _listener;
    private volatile bool _stopping;

    public bool IsFirstInstance { get; }

    public SingleInstance()
    {
        _mutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
        IsFirstInstance = createdNew;

        if (IsFirstInstance)
            _activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivateEventName);
    }

    /// <summary>第一个实例：起一个后台线程等价第二个实例的信号。</summary>
    public void StartListening(Action onActivateRequested)
    {
        if (!IsFirstInstance || _activateEvent is null)
            return;

        _listener = new Thread(() =>
        {
            while (!_stopping)
            {
                // 带超时地等，这样退出时不用再想办法唤醒线程
                if (!_activateEvent.WaitOne(500))
                    continue;

                if (_stopping)
                    return;

                try
                {
                    onActivateRequested();
                }
                catch
                {
                    // 激活失败不影响第一个实例继续运行
                }
            }
        })
        {
            IsBackground = true,
            Name = "WarnFlip.SingleInstance"
        };

        _listener.Start();
    }

    /// <summary>第二个实例：请求第一个实例到前台，然后自己退出。</summary>
    public void NotifyExisting()
    {
        try
        {
            ShellInterop.AllowSetForegroundWindowToAnyone();
        }
        catch
        {
            // 拿不到权限最多是「窗口没被拉到前台」，不至于让第二个实例失败
        }

        try
        {
            if (EventWaitHandle.TryOpenExisting(ActivateEventName, out var handle))
            {
                using (handle)
                    handle.Set();
            }
        }
        catch
        {
            // 第一个实例刚好退出：什么都不用做
        }
    }

    public void Dispose()
    {
        _stopping = true;

        _activateEvent?.Set(); // 立刻唤醒监听线程，不必等超时
        _activateEvent?.Dispose();

        try
        {
            _mutex.ReleaseMutex();
        }
        catch
        {
            // 不是持有者就算了
        }

        _mutex.Dispose();
    }
}
