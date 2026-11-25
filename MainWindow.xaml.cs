using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using WarnFlip.Core;
using WarnFlip.Sources;

namespace WarnFlip;

public partial class MainWindow : Window
{
    private string? _currentPath;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => TryLoadSelection(showErrorWhenEmpty: false);
    }

    private void RenameButton_Click(object sender, RoutedEventArgs e)
    {
        TryLoadSelection(showErrorWhenEmpty: true);
    }

    private void NameBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            CommitRename();
        }
    }

    private void TryLoadSelection(bool showErrorWhenEmpty)
    {
        var result = ExplorerSelectionSource.GetSelection();

        switch (result)
        {
            case SelectionResult.Found found:
                ApplySelection(found.Path);
                break;

            case SelectionResult.NoSelection:
                if (showErrorWhenEmpty)
                {
                    MessageBox.Show(
                        "没有在资源管理器中检测到选中的文件或文件夹。",
                        "RenameWarnFlip",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                break;

            case SelectionResult.ReadFailed failed:
                MessageBox.Show(
                    $"无法读取资源管理器选中项：{failed.Reason}",
                    "RenameWarnFlip - 错误",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                break;
        }
    }

    private void ApplySelection(string path)
    {
        _currentPath = path;
        PathText.Text = path;
        NameBox.Text = Path.GetFileName(path);
        NameBox.IsEnabled = true;
        NameBox.Focus();
        NameBox.SelectAll();
    }

    private void CommitRename()
    {
        if (string.IsNullOrEmpty(_currentPath))
        {
            return;
        }

        // 不做 Trim：尾随空格由校验器明确拒绝，静默截断会改掉用户本意
        var outcome = RenameService.Rename(_currentPath, NameBox.Text);

        if (!outcome.Success)
        {
            MessageBox.Show(
                outcome.Message,
                "RenameWarnFlip - 重命名失败",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        if (!outcome.Changed || outcome.NewPath is null)
        {
            // 名字没变：不是错误，把焦点交回输入框即可
            NameBox.Focus();
            NameBox.SelectAll();
            return;
        }

        _currentPath = outcome.NewPath;
        PathText.Text = _currentPath;
        NameBox.Text = Path.GetFileName(_currentPath);
        NameBox.Focus();
        NameBox.SelectAll();
    }
}