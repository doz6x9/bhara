using System.Globalization;

namespace Bhara.Core;

/// <summary>Plain-text error log (bhara.log). Cut back to an .old file when it passes 1 MB.</summary>
public static class Log
{
    private static readonly object Gate = new();
    private static string? _path;

    public static void Init(string path) => _path = path;

    public static void Warn(string message) => Write("WARN", message, null);

    public static void Error(string message, Exception? ex = null) => Write("ERROR", message, ex);

    private static void Write(string level, string message, Exception? ex)
    {
        if (_path is null) return;
        try
        {
            lock (Gate)
            {
                var fi = new FileInfo(_path);
                if (fi.Exists && fi.Length > 1_000_000) File.Move(_path, _path + ".old", overwrite: true);
                var line = $"{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)} [{level}] {message}";
                if (ex is not null) line += Environment.NewLine + ex;
                File.AppendAllText(_path, line + Environment.NewLine);
            }
        }
        catch
        {
            // Logging must never crash the app.
        }
    }
}
