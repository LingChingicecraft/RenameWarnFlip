using System.IO;

namespace WarnFlip.Core;

internal static class RenameService
{
    public static void Rename(string oldPath, string newPath)
    {
        if (Directory.Exists(oldPath))
        {
            Directory.Move(oldPath, newPath);
        }
        else if (File.Exists(oldPath))
        {
            File.Move(oldPath, newPath);
        }
        else
        {
            throw new FileNotFoundException("找不到源文件或文件夹。", oldPath);
        }
    }
}