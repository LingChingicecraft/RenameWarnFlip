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

        try
        {
            var dir = Path.GetDirectoryName(_currentPath);
            if (string.IsNullOrEmpty(dir))
            {
                throw new InvalidOperationException("无法解析所在目录。");
            }

            var newPath = Path.Combine(dir, newName);

            if (string.Equals(_currentPath, newPath, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            RenameService.Rename(_currentPath, newPath);

            _currentPath = newPath;
            PathText.Text = newPath;
            NameBox.Text = Path.GetFileName(newPath);
            NameBox.Focus();
            NameBox.SelectAll();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.ToString(), "RenameWarnFlip - 错误");
        }
    }
}