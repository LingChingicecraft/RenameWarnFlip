using System.Globalization;
using System.IO;
using System.Text;

namespace WarnFlip.Storage;

/// <summary>
/// 错误日志。
///
/// 只记录错误，不记录操作：日志要能回答「为什么失败」，不需要复现用户做了什么。
/// 每天一个文件，保留 7 天，启动时清理过期文件。
///
/// 任何一步失败都静默跳过——日志不能成为新的故障源。
/// 程序目录只读时，这里连目录都建不出来，仍然必须让应用照常运行。
/// </summary>
internal static class LogService
{
    private const int RetentionDays = 7;
    private const string Extension = ".log";
    private const string DateFormat = "yyyy-MM-dd";

    private static readonly object Gate = new();

    private static readonly string LogDirectory =
        Path.Combine(AppContext.BaseDirectory, "logs");

    public static void Initialize()
    {
        try
        {
            Directory.CreateDirectory(LogDirectory);
            CleanupExpired();
        }
        catch
        {
            // 目录不可写（只读模式）或创建失败：后续写入也会被吞掉
        }
    }

    public static void Error(string scope, string message) =>
        Write(scope, message, exception: null);

    public static void Error(string scope, Exception exception) =>
        Write(scope, exception.Message, exception);

    private static void Write(string scope, string message, Exception? exception)
    {
        try
        {
            var line = BuildLine(scope, message, exception);

            lock (Gate)
            {
                Directory.CreateDirectory(LogDirectory);
                File.AppendAllText(CurrentFilePath(), line, Encoding.UTF8);
            }
        }
        catch
        {
            // 写日志失败不影响应用
        }
    }

    private static string BuildLine(string scope, string message, Exception? exception)
    {
        var builder = new StringBuilder();

        builder.Append('[')
               .Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture))
               .Append("] ")
               .Append(scope)
               .Append(": ")
               .AppendLine(message);

        if (exception is not null)
            builder.AppendLine(exception.ToString());

        return builder.ToString();
    }

    private static string CurrentFilePath() =>
        Path.Combine(LogDirectory, DateTime.Now.ToString(DateFormat, CultureInfo.InvariantCulture) + Extension);

    private static void CleanupExpired()
    {
        var cutoff = DateTime.Now.Date.AddDays(-RetentionDays);

        foreach (var path in Directory.EnumerateFiles(LogDirectory, "*" + Extension))
        {
            try
            {
                var name = Path.GetFileNameWithoutExtension(path);
                if (!DateTime.TryParseExact(name, DateFormat, CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out var date))
                    continue; // 不是我们命名的文件，不动它

                if (date < cutoff)
                    File.Delete(path);
            }
            catch
            {
                // 单个文件删不掉就跳过
            }
        }
    }
}
