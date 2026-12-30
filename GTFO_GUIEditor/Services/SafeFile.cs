using System;
using System.IO;
using System.Text;

namespace GTFO_GUIEditor.Services;

/// <summary>
/// Crash-safe file writing. Content is written to a temporary file in the same directory,
/// flushed to disk, and then moved over the target, so an interrupted write never leaves
/// a truncated file behind.
/// </summary>
public static class SafeFile
{
    public const string BackupExtension = ".bak";

    private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    /// <summary>
    /// Atomically replaces <paramref name="path"/> with <paramref name="contents"/> (UTF-8, no BOM).
    /// When <paramref name="keepBackup"/> is true, the previous file is kept as <c>path + ".bak"</c>.
    /// </summary>
    public static void WriteAllText(string path, string contents, bool keepBackup = false)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("File path cannot be null or whitespace.", nameof(path));
        }

        string fullPath = Path.GetFullPath(path);
        string directory = Path.GetDirectoryName(fullPath)
            ?? throw new ArgumentException($"Path has no parent directory: {path}", nameof(path));
        Directory.CreateDirectory(directory);

        string tempPath = Path.Combine(directory, $".{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(stream, Utf8NoBom))
            {
                writer.Write(contents);
                writer.Flush();
                stream.Flush(flushToDisk: true);
            }

            if (keepBackup && File.Exists(fullPath))
            {
                File.Copy(fullPath, fullPath + BackupExtension, overwrite: true);
            }

            File.Move(tempPath, fullPath, overwrite: true);
        }
        catch
        {
            TryDelete(tempPath);
            throw;
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
