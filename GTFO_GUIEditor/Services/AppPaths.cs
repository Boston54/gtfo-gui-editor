using System;
using System.IO;

namespace GTFO_GUIEditor.Services;

/// <summary>
/// Central location for per-user editor data (settings, recent files, logs).
/// </summary>
public static class AppPaths
{
    public const string AppFolderName = "GTFO_GUIEditor";

    /// <summary>
    /// Per-user data directory, e.g. <c>%APPDATA%\GTFO_GUIEditor</c>. Falls back to local app data,
    /// the user profile, and finally the temp directory. The directory is created if possible.
    /// </summary>
    public static string UserDataDirectory
    {
        get
        {
            string root = FirstNonEmpty(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                Path.GetTempPath());

            string dir = Path.Combine(root, AppFolderName);
            try
            {
                Directory.CreateDirectory(dir);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Callers surface the failure when they try to write into the directory.
            }

            return dir;
        }
    }

    public static string GetUserDataFile(string fileName) => Path.Combine(UserDataDirectory, fileName);

    private static string FirstNonEmpty(params string[] candidates)
    {
        foreach (string candidate in candidates)
        {
            if (!string.IsNullOrWhiteSpace(candidate))
            {
                return candidate;
            }
        }

        return Path.GetTempPath();
    }
}
