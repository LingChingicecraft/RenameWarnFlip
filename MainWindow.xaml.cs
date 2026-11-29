using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using WarnFlip.Core;
using WarnFlip.Localization;
using WarnFlip.Platform;
using WarnFlip.Sources;
using WarnFlip.Storage;
using WarnFlip.Themes;
using WarnFlip.Views;

// 同 App.xaml.cs：命名空间用 WarnFlip 只是为了写起来短，
// 界面上、任务栏里、文件属性中显示的都是产品名 RenameWarnFlip。
namespace WarnFlip;

/// <summary>当前操作目标。后缀标签往哪个框写入、哪一行高亮，都由它决定。</summary>
internal enum InputTarget
{
    None,
    Rename,
    Create
}

public partial class MainWindow : Window
{
    private InputTarget _target = InputTarget.None;
    private string? _currentPath;
    private bool _isWindowActive = true;
    private bool _suppressTopmostToggle;
    private readonly HotkeyManager _hotkey;

    /// <summary>热键压回去之前的状态：最小化再呼出时要回到原样，不能把最大化过的窗口退成普通大小。</summary>
    private WindowState _stateBeforeMinimize = WindowState.Normal;

    /// <summary>当前轮询周期（毫秒）。启动时从设置载入，高级设置改动后立即生效。</summary>
    private int _pollIntervalMs = PollTiers.Default;

    /// <summary>动作类状态提示的自动消失计时；轮询状态不受它影响。</summary>
    private readonly DispatcherTimer _statusClearTimer = new()
    {
        Interval = TimeSpan.FromSeconds(6),
    };

    private readonly DispatcherTimer _pollTimer = new()
    {
        Interval = TimeSpan.FromMilliseconds(PollTiers.Default)
    };

    public MainWindow()
    {
        InitializeComponent();

        _hotkey = new HotkeyManager(OnHotkeyPressed);

        SuffixBar.SuffixClicked += OnSuffixClicked;
        SuffixBar.SuffixAdded += (_, _) => { PersistSuffixes(); _catalogWindow?.Reload(); };
        SuffixBar.SuffixRemoved += (_, _) => { PersistSuffixes(); _catalogWindow?.Reload(); };
        SuffixBar.Notice += (_, message) => SetError(message, autoClear: true);
        SuffixBar.CatalogRequested += (_, _) => ShowSuffixCatalog();

        _pollTimer.Tick += OnPollTick;
        _statusClearTimer.Tick += OnStatusClearTick;

        // 位置与分栏比例要在窗口显示之前还原，否则会先在中屏闪一下再跳过去
        var settings = SettingsStore.Load();
        RestorePlacement(settings);
        ApplyColumnRatio(settings.RightColumnRatio);

        Loaded += OnLoaded;
        Activated += OnActivated;
        Deactivated += OnDeactivated;
        StateChanged += OnStateChanged;
        Closing += OnClosing;
    }

    // ============ 窗口位置与分栏比例 ============

    /// <summary>
    /// 还原窗口位置与宽度。位置不可用（多显示器拔插、分辨率变化）时保持居中，
    /// 不要把一个看不见的窗口丢到屏幕外。
    /// </summary>
    private void RestorePlacement(AppSettings settings)
    {
        if (settings.WindowWidth <= 0)
            return; // 首次运行：没有记忆，保持 CenterScreen

        var width = Math.Max(MinWidth, settings.WindowWidth);
        width = Math.Min(width, SystemParameters.VirtualScreenWidth);

        if (!IsPlacementUsable(settings.WindowX, settings.WindowY, width))
            return;

        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = settings.WindowX;
        Top = settings.WindowY;
        Width = width;
    }

    private static bool IsPlacementUsable(double left, double top, double width)
    {
        var virtualLeft = SystemParameters.VirtualScreenLeft;
        var virtualTop = SystemParameters.VirtualScreenTop;
        var virtualRight = virtualLeft + SystemParameters.VirtualScreenWidth;
        var virtualBottom = virtualTop + SystemParameters.VirtualScreenHeight;

        // 至少标题栏那一条要落在虚拟屏幕里，否则窗口拖不回来
        const double titleBarHeight = 30;

        return left + width > virtualLeft
               && left < virtualRight
               && top + titleBarHeight > virtualTop
               && top < virtualBottom;
    }

    private void ApplyColumnRatio(double rightRatio)
    {
        // 损坏或过分的比例直接忽略，保持 XAML 里的默认值
        if (rightRatio is <= 0.05 or >= 0.95)
            return;

        LeftColumn.Width = new GridLength(1 - rightRatio, GridUnitType.Star);
        RightColumn.Width = new GridLength(rightRatio, GridUnitType.Star);
    }

    private double CurrentRightRatio()
    {
        var left = LeftColumn.ActualWidth;
        var right = RightColumn.ActualWidth;
        var total = left + right;

        return total <= 0 ? 2.0 / 7.0 : right / total;
    }

    /// <summary>
    /// 落盘位置与比例。最小化时 Left/Top 是不可信的值，改用 RestoreBounds。
    /// </summary>
    private void SavePlacement()
    {
        var bounds = WindowState == WindowState.Normal
            ? new Rect(Left, Top, ActualWidth, ActualHeight)
            : RestoreBounds;

        var settings = SettingsStore.Load();
        settings.WindowX = bounds.Left;
        settings.WindowY = bounds.Top;
        settings.WindowWidth = bounds.Width;
        settings.RightColumnRatio = CurrentRightRatio();
        SettingsStore.Save(settings);
    }

    // ============ 生命周期 ============

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var settings = SettingsStore.Load();

        SuffixBar.SetItems(settings.Suffixes);
        ApplyPollInterval(settings.PollIntervalMs);
        BuildLanguageLinks();

        ApplyResidentMode(TopmostCheck.IsChecked == true);
        UpdateTargetVisuals();
        UpdateTitle();
        RefreshSelection(announce: false);

        _pollTimer.Start();
    }

    // ============ 说明 / 关于 ============

    private HelpWindow? _helpWindow;
    private SuffixCatalogWindow? _catalogWindow;
    private AboutWindow? _aboutWindow;

    /// <summary>非模态：不锁死主窗口。已开着就激活，不重复创建。</summary>
    private void Help_Click(object sender, RoutedEventArgs e)
    {
        if (_helpWindow is not null && _helpWindow.IsLoaded)
        {
            _helpWindow.Activate();
            return;
        }

        _helpWindow = new HelpWindow { Owner = this };
        _helpWindow.Closed += (_, _) => _helpWindow = null;
        _helpWindow.Show();
    }

    private void About_Click(object sender, RoutedEventArgs e)
    {
        if (_aboutWindow is not null && _aboutWindow.IsLoaded)
        {
            _aboutWindow.Activate();
            return;
        }

        _aboutWindow = new AboutWindow { Owner = this };
        _aboutWindow.Closed += (_, _) => _aboutWindow = null;
        _aboutWindow.Show();
    }

    private void ShowSuffixCatalog()
    {
        if (_catalogWindow is not null && _catalogWindow.IsLoaded)
        {
            _catalogWindow.Activate();
            return;
        }

        _catalogWindow = new SuffixCatalogWindow { Owner = this };

        // 参考窗口自己不持有列表：读与写都回到 SuffixBar，
        // 免得出现「窗口里能加、标签上却没有」的半套状态
        _catalogWindow.CurrentSuffixes = () => SuffixBar.Items;
        _catalogWindow.AddSuffix = raw =>
            SuffixBar.TryAddSuffix(raw, out var notice) ? null : notice;

        _catalogWindow.Closed += (_, _) => _catalogWindow = null;
        _catalogWindow.Show();
    }

    private void ApplyPollInterval(int ms)
    {
        // 夹到最近挡位：损坏的配置不只当作默认值草草了事
        _pollIntervalMs = PollTiers.Normalize(ms);
        _pollTimer.Interval = TimeSpan.FromMilliseconds(_pollIntervalMs);
    }

    private void AdvancedSettings_Click(object sender, RoutedEventArgs e)
    {
        var window = new AdvancedSettingsWindow(_pollIntervalMs, ThemeService.IsDark)
        {
            Owner = this
        };

        // 内存即时生效：拖动/勾选时主窗口定时器立刻改周期，不等关闭
        window.PollIntervalChanged += (_, ms) => ApplyPollInterval(ms);

        window.ShowDialog();
    }

    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _pollTimer.Stop();
        _hotkey.Dispose();
        ThemeService.Changed -= OnThemeChanged;

        SavePlacement();
    }

    // ============ 标题栏配色 ============

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        ApplyTitleBarTheme();
        ThemeService.Changed += OnThemeChanged;
    }

    private void OnThemeChanged(object? sender, bool dark) => ApplyTitleBarTheme();

    /// <summary>
    /// 系统绘制的标题栏不认 DynamicResource，只能通过 DWM 属性逐窗口设置。
    /// </summary>
    private void ApplyTitleBarTheme() =>
        ShellInterop.SetDarkTitleBar(new WindowInteropHelper(this).Handle, ThemeService.IsDark);

    /// <summary>
    /// 第二个实例请求把本窗口带到前台。
    /// 由 SingleInstance 的监听线程调用，所以必须切回 UI 线程。
    /// </summary>
    public void ActivateFromSecondInstance()
    {
        Dispatcher.Invoke(() =>
        {
            if (WindowState == WindowState.Minimized)
                WindowState = WindowState.Normal;

            Show();
            ShellInterop.ForceForeground(new WindowInteropHelper(this).Handle);
            Activate();
            RefreshSelection(announce: false);
        });
    }

    // ============ 轮询 ============

    private void OnPollTick(object? sender, EventArgs e)
    {
        // 最小化或不可见时不读：没人看得见，读了只是白花 CPU
        if (WindowState == WindowState.Minimized || !IsVisible)
            return;

        RefreshSelection(announce: false);
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        // 最小化期间跳过 tick，恢复时立刻补一次，不等下一个周期
        if (WindowState != WindowState.Minimized)
            RefreshSelection(announce: false);
    }

    /// <summary>
    /// 后缀列表的落盘。
    /// 先 Load 再改单个字段再 Save：以后新增的字段不会被这次写入清空。
    /// </summary>
    private void PersistSuffixes()
    {
        var settings = SettingsStore.Load();
        settings.Suffixes = SuffixBar.Items.ToList();
        SettingsStore.Save(settings);
    }

    private void OnActivated(object? sender, EventArgs e)
    {
        _isWindowActive = true;
        UpdateTargetVisuals();
        RefreshSelection(announce: false);
    }

    private void OnDeactivated(object? sender, EventArgs e)
    {
        // 只是降低高亮的视觉强度；操作目标本身不解耦（D-005）
        _isWindowActive = false;
        UpdateTargetVisuals();
    }

    // ============ 操作目标：单向锁存 ============

    private void NameBox_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e) =>
        SetTarget(InputTarget.Rename);

    private void CreateBox_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e) =>
        SetTarget(InputTarget.Create);

    /// <summary>
    /// 建立操作目标。只在「从无到有 / 换目标」时生效，之后永不自动回退。
    /// </summary>
    private void SetTarget(InputTarget target)
    {
        if (_target == target)
            return;

        _target = target;

        // 全选发生在目标建立时，而不是载入选中项时：
        // 否则要么自动夺焦点（替用户做选择），要么全选被点击位置冲掉
        if (target == InputTarget.Rename)
            NameBox.SelectAll();

        UpdateTargetVisuals();
        UpdateTitle();
    }

    private void UpdateTargetVisuals()
    {
        ApplyRowVisual(RenameRow, RenameLabel, InputTarget.Rename);
        ApplyRowVisual(CreateRow, CreateLabel, InputTarget.Create);

        // 无目标时后缀标签不可用，但 [+ 添加] 仍然可用——
        // 加后缀是配置动作，不依赖当前选中项
        SuffixBar.SetChipsEnabled(_target != InputTarget.None);
    }

    /// <summary>
    /// 后缀标签只写入当前目标的输入框，绝不提交（D-006）。
    /// 没有提交点就没有不可逆损失，误点只是框里多几个字，看得见也改得掉。
    /// </summary>
    private void OnSuffixClicked(object? sender, string suffix)
    {
        var box = _target switch
        {
            InputTarget.Rename => NameBox,
            InputTarget.Create => CreateBox,
            _ => null
        };

        if (box is null)
            return;

        box.Text = FileNameComposer.Apply(box.Text, suffix);
        box.Focus();
        box.CaretIndex = box.Text.Length;
        SetInfo(string.Format(LocalizationService.Get("StatusSuffixApplied"), suffix), autoClear: true);
    }

    private void ApplyRowVisual(Border row, TextBlock label, InputTarget target)
    {
        var isTarget = _target == target;

        // 逻辑层：目标只由用户改变；视觉层：失焦时降饱和
        var brushKey = isTarget
            ? (_isWindowActive ? "AccentBrush" : "AccentMutedBrush")
            : "TransparentBrush";

        row.SetResourceReference(Border.BorderBrushProperty, brushKey);
        label.FontWeight = isTarget ? FontWeights.SemiBold : FontWeights.Normal;
    }

    private void UpdateTitle()
    {
        // 无选中项优先于无目标：两个未知同时出现时只报上游那条
        Title = _currentPath is not null && _target == InputTarget.None
            ? $"RenameWarnFlip — {LocalizationService.Get("TitleHint")}"
            : "RenameWarnFlip";
    }

    // ============ 选中项同步 ============

    private void RefreshSelection(bool announce)
    {
        var result = ExplorerSelectionSource.GetSelection();

        switch (result)
        {
            case SelectionResult.Found found:
                ApplySelection(found.Path, found.Count);
                break;

            case SelectionResult.NoSelection:
                ClearSelection();
                if (announce)
                    SetInfo(LocalizationService.Get("NoSelectionHint"));
                break;

            case SelectionResult.ReadFailed failed:
                // 轮询下同一失败会连续出现：文案没变就不再重设、也不再写日志，
                // 否则 100ms 挡下日志会被刷爆
                var message = string.Format(LocalizationService.Get("StatusReadFailed"), failed.Reason);
                if (StatusText.Text != message)
                {
                    SetError(message);
                    LogService.Error("Selection", failed.Reason);
                }
                break;
        }
    }

    private void ApplySelection(string path, int count)
    {
        // 同一目标：绝不覆盖用户已经输入的名字
        if (string.Equals(path, _currentPath, StringComparison.OrdinalIgnoreCase))
            return;

        _currentPath = path;
        PathText.Text = path;
        NameBox.IsEnabled = true;
        CreateBox.IsEnabled = true;
        NameBox.Text = Path.GetFileName(path);

        if (_target == InputTarget.Rename)
            NameBox.SelectAll();

        SetInfo(count > 1
            ? string.Format(LocalizationService.Get("StatusMultiSelect"), count)
            : string.Empty);

        UpdateTitle();
    }

    private void ClearSelection()
    {
        // 轮询下「无选中项」会连续出现，状态没变就不碰 UI，避免每 tick 触发一次布局
        if (_currentPath is null)
            return;

        _currentPath = null;
        PathText.Text = LocalizationService.Get("NoSelection");
        NameBox.IsEnabled = false;
        CreateBox.IsEnabled = false;

        // 不清空输入框内容：那是用户敲进去的草稿，清掉等于替用户做决定
        UpdateTitle();
    }

    /// <summary>
    /// 提交前重读一次选中项（规范 §3.2 不变量）。
    /// 界面上显示的路径只是「上一次读到的缓存」，不作为操作依据。
    /// 返回 false 表示应当放弃本次操作。
    /// </summary>
    private bool TryRefreshBeforeCommit()
    {
        var result = ExplorerSelectionSource.GetSelection();

        switch (result)
        {
            case SelectionResult.Found found:
                if (!string.Equals(found.Path, _currentPath, StringComparison.OrdinalIgnoreCase))
                    ApplySelection(found.Path, found.Count);
                return true;

            case SelectionResult.NoSelection:
                ClearSelection();
                SetError(LocalizationService.Get("StatusSelectionLost"), autoClear: true);
                return false;

            default:
                // 读不出来时沿用上一次读到的路径：一次抖动不该打断用户，
                // 若目标真的不在了，RenameService 会给出明确的 SourceMissing。
                return true;
        }
    }

    // ============ 重命名 ============

    private void RenameButton_Click(object sender, RoutedEventArgs e) => CommitRename();

    private void NameBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            CommitRename();
    }

    private void CommitRename()
    {
        SetTarget(InputTarget.Rename);

        if (_currentPath is null)
        {
            SetError(LocalizationService.Get("StatusNeedSelection"), autoClear: true);
            return;
        }

        if (!TryRefreshBeforeCommit())
            return;

        var oldPath = _currentPath;
        var outcome = RenameService.Rename(oldPath, NameBox.Text);

        if (!outcome.Success)
        {
            if (outcome.Cause is not null)
                LogService.Error("Rename", outcome.Cause);
            else
                LogService.Error("Rename", outcome.Message);

            SetError(outcome.Message, autoClear: true);
            NameBox.Focus();
            NameBox.SelectAll();
            return;
        }

        if (!outcome.Changed || outcome.NewPath is null)
        {
            SetInfo(LocalizationService.Get("RenameUnchanged"), autoClear: true);
            NameBox.Focus();
            NameBox.SelectAll();
            return;
        }

        _currentPath = outcome.NewPath;

        // 不通知 Shell 的话，资源管理器会继续显示旧名字，用户会以为失败
        ShellInterop.NotifyRenamed(oldPath, _currentPath, Directory.Exists(_currentPath));

        PathText.Text = _currentPath;
        NameBox.Text = Path.GetFileName(_currentPath);
        NameBox.Focus();
        NameBox.SelectAll();
        SetInfo(LocalizationService.Get("StatusRenamed"), autoClear: true);
    }

    // ============ 新建空文件 ============

    private void CreateButton_Click(object sender, RoutedEventArgs e) => CommitCreate();

    private void CreateBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            CommitCreate();
    }

    private void CommitCreate()
    {
        SetTarget(InputTarget.Create);

        var validation = RenameValidator.Validate(CreateBox.Text);
        if (!validation.IsValid)
        {
            SetError(validation.Message, autoClear: true);
            CreateBox.Focus();
            return;
        }

        if (!TryRefreshBeforeCommit())
            return;

        var targetDir = ResolveCreateDirectory();
        if (targetDir is null)
        {
            SetError(LocalizationService.Get("StatusNeedCreateDir"), autoClear: true);
            return;
        }

        var fullPath = Path.Combine(targetDir, CreateBox.Text);

        try
        {
            // FileMode.CreateNew：由内核判定「已存在」，不做「先查后建」
            using var stream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write);
        }
        catch (Exception ex)
        {
            LogService.Error("Create", ex);

            var error = RenameErrorClassifier.Classify(ex);
            SetError(RenameMessages.For(error), autoClear: true);
            return;
        }

        ShellInterop.NotifyCreated(fullPath);

        var createdName = CreateBox.Text;
        CreateBox.Text = string.Empty;
        CreateBox.Focus();
        SetInfo(string.Format(LocalizationService.Get("StatusCreated"), createdName), autoClear: true);
    }

    /// <summary>
    /// 新建的目标目录：
    ///   选中文件夹 → 父目录（同级）
    ///   选中文件   → 所在目录
    ///   驱动器根 / UNC 根 没有父目录，就用它自己（不要误报「请先选中」）
    /// </summary>
    private string? ResolveCreateDirectory()
    {
        if (_currentPath is null)
            return null;

        if (Directory.Exists(_currentPath))
            return Path.GetDirectoryName(_currentPath) ?? _currentPath;

        if (File.Exists(_currentPath))
            return Path.GetDirectoryName(_currentPath);

        return null;
    }

    // ============ 其他 ============

    private void RefreshButton_Click(object sender, RoutedEventArgs e) =>
        RefreshSelection(announce: true);

    private void TopmostCheck_Changed(object sender, RoutedEventArgs e)
    {
        // XAML 里 IsChecked="True" 会在 InitializeComponent 期间触发一次
        if (!IsLoaded || _suppressTopmostToggle)
            return;

        ApplyResidentMode(TopmostCheck.IsChecked == true);
    }

    /// <summary>
    /// 置顶与热键是同一件事：置顶 = 常驻待命 = 授权全局热键。
    /// 注册失败必须把 UI 一起回滚，不能留下「看起来常驻、其实按不出来」的状态。
    /// </summary>
    private void ApplyResidentMode(bool enabled)
    {
        Topmost = enabled;

        if (!enabled)
        {
            _hotkey.Unregister();
            SetInfo(string.Empty);
            return;
        }

        var hwnd = new WindowInteropHelper(this).EnsureHandle();
        if (_hotkey.TryRegister(hwnd))
            return;

        _suppressTopmostToggle = true;
        TopmostCheck.IsChecked = false;
        _suppressTopmostToggle = false;
        Topmost = false;
        LogService.Error("Hotkey", "Alt+/ registration failed; resident mode disabled.");
        SetError(LocalizationService.Get("StatusHotkeyBusy"));
    }

    private void OnHotkeyPressed()
    {
        // 同一个键既是「叫出来」也是「压回去」：已经在屏幕上就最小化，
        // 最小化了就恢复。恢复时回到最小化之前的状态。
        if (WindowState != WindowState.Minimized)
        {
            _stateBeforeMinimize = WindowState;
            WindowState = WindowState.Minimized;
            return;
        }

        WindowState = _stateBeforeMinimize == WindowState.Maximized
            ? WindowState.Maximized
            : WindowState.Normal;

        Activate();
        RefreshSelection(announce: true);

        // 已经有目标就回到那个框；没有就只把窗口叫出来，不替用户选
        switch (_target)
        {
            case InputTarget.Rename:
                NameBox.Focus();
                break;
            case InputTarget.Create:
                CreateBox.Focus();
                break;
        }
    }

    // ============ 语言 ============

    /// <summary>
    /// 语言链接按 Locales/languages.json 的声明生成，不写死语言数量与顺序。
    /// </summary>
    private void BuildLanguageLinks()
    {
        LanguagePanel.Children.Clear();

        var normalStyle = (Style)FindResource("LinkButton");
        var activeStyle = (Style)FindResource("LinkButtonActive");
        var current = LocalizationService.CurrentCulture;

        foreach (var locale in LocalizationService.Available)
        {
            var isCurrent = string.Equals(locale.Code, current, StringComparison.OrdinalIgnoreCase);

            // 当前语言换样式而不是设本地 Foreground：
            // 本地值优先级高于模板触发器，会把悬停变色压掉
            var button = new Button
            {
                Content = locale.DisplayName,
                Style = isCurrent ? activeStyle : normalStyle,
                Tag = locale.Code
            };

            button.Click += LanguageButton_Click;
            LanguagePanel.Children.Add(button);
        }
    }

    private void LanguageButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string code })
            return;

        if (string.Equals(code, LocalizationService.CurrentCulture, StringComparison.OrdinalIgnoreCase))
            return;

        ApplyLanguage(code);
    }

    /// <summary>
    /// 换语言：替换资源字典（与主题同一条路径）。
    /// XAML 里的文案由 DynamicResource 自动跟随；代码里生成的那些要手动重建。
    /// </summary>
    private void ApplyLanguage(string code)
    {
        LocalizationService.Apply(code);

        BuildLanguageLinks();
        SuffixBar.RefreshTexts();
        _catalogWindow?.ReloadLanguage();
        UpdateTitle();

        if (_currentPath is null)
            PathText.Text = LocalizationService.Get("NoSelection");

        var settings = SettingsStore.Load();
        settings.Language = code;
        SettingsStore.Save(settings);
    }

    // ============ 左右分栏 ============

    /// <summary>
    /// 拖分隔线调整左右两组宽度。
    ///
    /// 只改两列的星号比例，不写死像素：两组宽度之和恒等于可用宽度，
    /// 窗口变大变小时两边按当前比例一起缩放——这也就是「两组宽度作和才是窗口宽度」。
    /// 拖到任一侧的最小宽度时停止，不把输入框挤没。
    /// </summary>
    private void Splitter_DragDelta(object sender, DragDeltaEventArgs e)
    {
        var left = LeftColumn.ActualWidth + e.HorizontalChange;
        var right = RightColumn.ActualWidth - e.HorizontalChange;

        if (left < LeftColumn.MinWidth || right < RightColumn.MinWidth)
            return;

        var total = left + right;
        if (total <= 0)
            return;

        LeftColumn.Width = new GridLength(left / total, GridUnitType.Star);
        RightColumn.Width = new GridLength(right / total, GridUnitType.Star);
    }

    private void SetInfo(string text, bool autoClear = false)
    {
        StatusText.Text = text;
        StatusText.SetResourceReference(TextBlock.ForegroundProperty, "MutedTextBrush");
        ArmStatusClear(autoClear);
    }

    private void SetError(string text, bool autoClear = false)
    {
        StatusText.Text = text;
        StatusText.SetResourceReference(TextBlock.ForegroundProperty, "ErrorTextBrush");
        ArmStatusClear(autoClear);
    }

    /// <summary>
    /// 动作类提示（改名成功、名字非法、后缀重复）只和"刚才那一下"有关，
    /// 说完就该消失；轮询得到的状态（无选中、多选、热键被占用）是持续状态，
    /// 常驻才对——它们会随状态变化自己更新。
    /// </summary>
    private void ArmStatusClear(bool autoClear)
    {
        _statusClearTimer.Stop();

        if (autoClear && !string.IsNullOrEmpty(StatusText.Text))
            _statusClearTimer.Start();
    }

    private void OnStatusClearTick(object? sender, EventArgs e)
    {
        _statusClearTimer.Stop();
        StatusText.Text = string.Empty;
    }
}
