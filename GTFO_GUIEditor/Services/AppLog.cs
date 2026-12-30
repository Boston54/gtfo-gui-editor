using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;

namespace GTFO_GUIEditor.Services;

/// <summary>
/// Minimal thread-safe file logger used to record errors that are handled (and not shown as a crash)
/// so they are still diagnosable. Logging never throws.
/// </summary>
public static class AppLog
{
    private const long MaxLogSizeBytes = 1024 * 1024;
    private static readonly object Sync = new();

    /// <summary>Overrides the log file location (used by tests). Defaults to <c>%APPDATA%\GTFO_GUIEditor\editor.log</c>.</summary>
    public static string? CustomLogFilePath { get; set; }

    public static string LogFilePath => !string.IsNullOrWhiteSpace(CustomLogFilePath)
        ? CustomLogFilePath
        : AppPaths.GetUserDataFile("editor.log");

    public static void Info(string message) => Write("INFO", message, null);

    public static void Warn(string message, Exception? exception = null) => Write("WARN", message, exception);

    public static void Error(string message, Exception? exception = null) => Write("ERROR", message, exception);

    private static void Write(string level, string message, Exception? exception)
    {
        string line = string.Create(CultureInfo.InvariantCulture,
            $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}");
        if (exception != null)
        {
            line += Environment.NewLine + exception;
        }

        Debug.WriteLine(line);

        try
        {
            lock (Sync)
            {
                string path = LogFilePath;
                var info = new FileInfo(path);
                if (info.Exists && info.Length > MaxLogSizeBytes)
                {
                    File.Move(path, path + ".old", overwrite: true);
                }

                File.AppendAllText(path, line + Environment.NewLine);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Logging must never break the application.
        }
    }
}
