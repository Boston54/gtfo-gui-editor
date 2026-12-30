using System;
using System.IO;
using System.Linq;
using System.Text;

namespace GTFO_GUIEditor.Services;

/// <summary>
/// Helpers for turning untrusted text (user-entered names, values read from imported JSON) into
/// file names and for verifying that resolved paths stay inside an expected directory.
/// </summary>
public static class PathSafety
{
    public const int DefaultMaxFileNameLength = 120;

    private static readonly char[] InvalidFileNameChars = Path.GetInvalidFileNameChars()
        .Concat(new[] { '/', '\\', ':' })
        .Distinct()
        .ToArray();

    private static readonly string[] ReservedWindowsNames =
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
    };

    /// <summary>
    /// Converts <paramref name="name"/> into a single safe file-name component (no directory parts).
    /// Invalid characters become '_', trailing dots/spaces are removed, and the result is truncated.
    /// Returns <c>null</c> when nothing usable remains or the name is reserved on Windows.
    /// </summary>
    public static string? SanitizeFileNameComponent(string? name, int maxLength = DefaultMaxFileNameLength)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;

        var builder = new StringBuilder(name.Length);
        foreach (char c in name)
        {
            builder.Append(InvalidFileNameChars.Contains(c) ? '_' : c);
        }

        string result = builder.ToString().Trim();
        if (result.Length > maxLength)
        {
            result = result[..maxLength];
        }

        result = result.TrimEnd('.', ' ');
        if (result.Length == 0 || result.All(c => c == '_' || c == '.'))
        {
            return null;
        }

        return IsReservedWindowsName(result) ? null : result;
    }

    /// <summary>
    /// True when <paramref name="name"/> can be used verbatim as a single file-name component:
    /// no path separators, no invalid characters, not "." or "..", and not a reserved device name.
    /// </summary>
    public static bool IsSafeFileNameComponent(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        if (name == "." || name == "..") return false;
        if (name.IndexOfAny(InvalidFileNameChars) >= 0) return false;
        if (name.EndsWith('.') || name.EndsWith(' ')) return false;
        return !IsReservedWindowsName(name);
    }

    /// <summary>True when <paramref name="path"/> resolves to a location inside <paramref name="directory"/>.</summary>
    public static bool IsPathInsideDirectory(string path, string directory)
    {
        if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(directory)) return false;

        string fullDirectory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory)) + Path.DirectorySeparatorChar;
        string fullPath = Path.GetFullPath(path);
        return fullPath.StartsWith(fullDirectory, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsReservedWindowsName(string name)
    {
        int dot = name.IndexOf('.');
        string stem = (dot >= 0 ? name[..dot] : name).TrimEnd(' ');
        return ReservedWindowsNames.Contains(stem, StringComparer.OrdinalIgnoreCase);
    }
}
