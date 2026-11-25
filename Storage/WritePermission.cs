using System.IO;

namespace WarnFlip.Storage;

/// <summary>
/// 目录可写检测。
///
/// 不看 ACL，直接试写一个文件再删掉——这是唯一能同时覆盖
/// 「权限不足」「只读介质」「网络盘断连」「被策略限制」的判定方式。
/// </summary>
internal static class WritePermission
{
    public static bool IsWritable(string directory)
    {
        if (string.IsNullOrEmpty(directory))
            return false;

        try
        {
            var probe = Path.Combine(directory, ".warnflip-write-test-" + Guid.NewGuid().ToString("N"));

            // DeleteOnClose：即使中途抛异常，也不会留下垃圾文件
            using var stream = new FileStream(
                probe,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 1,
                FileOptions.DeleteOnClose);

            stream.WriteByte(0);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
