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
        try
        {
            var path = ExplorerSelectionSource.GetFirstSelectedPath();
            if (string.IsNullOrEmpty(path))
            {
                if (showErrorWhenEmpty)
                {
                    MessageBox.Show(
                        "没有在资源管理器中检测到选中的文件或文件夹。",
                        "RenameWarnFlip",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                return;
            }

            _currentPath = path;
            PathText.Text = path;
            NameBox.Text = Path.GetFileName(path);
            NameBox.IsEnabled = true;
            NameBox.Focus();
            NameBox.SelectAll();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.ToString(), "RenameWarnFlip - 错误");
        }
    }

    private void CommitRename()
    {
        if (string.IsNullOrEmpty(_currentPath))
        {
            return;
        }

        var newName = NameBox.Text.Trim();
        if (string.IsNullOrEmpty(newName))
        {
            MessageBox.Show("新名字不能为空。", "RenameWarnFlip");
            return;
        }

        var dir = Path.GetDirectoryName(_currentPath);
        if (string.IsNullOrEmpty(dir))
        {
            MessageBox.Show("无法解析所在目录。", "RenameWarnFlip");
            return;
        }

        var outcome = RenameService.Rename(_currentPath, Path.Combine(dir, newName));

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