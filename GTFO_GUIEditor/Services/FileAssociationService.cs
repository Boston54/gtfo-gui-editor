using System;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace GTFO_GUIEditor.Services;

public static class FileAssociationService
{
    public const string ProgId = "GTFOLevelEditor.Rundown";
    private const string Extension = ".rundown";
    private const string Description = "GTFO Level Editor Rundown Project";
    private const string ApplicationName = "GTFO_GUIEditor.exe";

    public static void Register(RegistryKey classesRoot, string executablePath)
    {
        ArgumentNullException.ThrowIfNull(classesRoot);
        string fullExecutablePath = Path.GetFullPath(executablePath);
        string quotedExecutable = $"\"{fullExecutablePath}\" \"%1\"";

        using (RegistryKey progIdKey = classesRoot.CreateSubKey(ProgId, writable: true)!)
        {
            progIdKey.SetValue(null, Description, RegistryValueKind.String);
            progIdKey.SetValue("FriendlyTypeName", Description, RegistryValueKind.String);
            using RegistryKey iconKey = progIdKey.CreateSubKey("DefaultIcon", writable: true)!;
            iconKey.SetValue(null, $"\"{fullExecutablePath}\",0", RegistryValueKind.String);
            using RegistryKey commandKey = progIdKey.CreateSubKey(@"shell\open\command", writable: true)!;
            commandKey.SetValue(null, quotedExecutable, RegistryValueKind.String);
        }

        using (RegistryKey extensionKey = classesRoot.CreateSubKey(Extension, writable: true)!)
        {
            string? existingDefault = extensionKey.GetValue(null) as string;
            if (string.IsNullOrWhiteSpace(existingDefault) ||
                string.Equals(existingDefault, ProgId, StringComparison.OrdinalIgnoreCase))
            {
                extensionKey.SetValue(null, ProgId, RegistryValueKind.String);
            }

            using RegistryKey openWithKey = extensionKey.CreateSubKey("OpenWithProgids", writable: true)!;
            openWithKey.SetValue(ProgId, string.Empty, RegistryValueKind.String);
        }

        using (RegistryKey applicationKey = classesRoot.CreateSubKey($@"Applications\{ApplicationName}", writable: true)!)
        {
            applicationKey.SetValue("FriendlyAppName", "GTFO Level Editor", RegistryValueKind.String);
            using RegistryKey supportedTypesKey = applicationKey.CreateSubKey("SupportedTypes", writable: true)!;
            supportedTypesKey.SetValue(Extension, string.Empty, RegistryValueKind.String);
            using RegistryKey commandKey = applicationKey.CreateSubKey(@"shell\open\command", writable: true)!;
            commandKey.SetValue(null, quotedExecutable, RegistryValueKind.String);
        }

        NotifyShell();
    }

    public static void Unregister(RegistryKey classesRoot, string executablePath)
    {
        ArgumentNullException.ThrowIfNull(classesRoot);
        string fullExecutablePath = Path.GetFullPath(executablePath);
        string expectedCommand = $"\"{fullExecutablePath}\" \"%1\"";

        using (RegistryKey? extensionKey = classesRoot.OpenSubKey(Extension, writable: true))
        {
            if (extensionKey != null)
            {
                if (string.Equals(extensionKey.GetValue(null) as string, ProgId, StringComparison.OrdinalIgnoreCase))
                {
                    extensionKey.DeleteValue(string.Empty, throwOnMissingValue: false);
                }

                using RegistryKey? openWithKey = extensionKey.OpenSubKey("OpenWithProgids", writable: true);
                openWithKey?.DeleteValue(ProgId, throwOnMissingValue: false);
                if (openWithKey?.ValueCount == 0 && openWithKey.SubKeyCount == 0)
                {
                    extensionKey.DeleteSubKeyTree("OpenWithProgids", throwOnMissingSubKey: false);
                }

                if (extensionKey.ValueCount == 0 && extensionKey.SubKeyCount == 0)
                {
                    classesRoot.DeleteSubKeyTree(Extension, throwOnMissingSubKey: false);
                }
            }
        }

        classesRoot.DeleteSubKeyTree(ProgId, throwOnMissingSubKey: false);

        using (RegistryKey? applicationKey = classesRoot.OpenSubKey($@"Applications\{ApplicationName}", writable: true))
        {
            if (applicationKey != null)
            {
                using RegistryKey? supportedTypesKey = applicationKey.OpenSubKey("SupportedTypes", writable: true);
                supportedTypesKey?.DeleteValue(Extension, throwOnMissingValue: false);
                if (supportedTypesKey?.ValueCount == 0 && supportedTypesKey.SubKeyCount == 0)
                {
                    applicationKey.DeleteSubKeyTree("SupportedTypes", throwOnMissingSubKey: false);
                }

                using RegistryKey? commandKey = applicationKey.OpenSubKey(@"shell\open\command", writable: true);
                if (commandKey != null &&
                    string.Equals(commandKey.GetValue(null) as string, expectedCommand, StringComparison.OrdinalIgnoreCase))
                {
                    commandKey.DeleteValue(string.Empty, throwOnMissingValue: false);
                    applicationKey.DeleteSubKeyTree(@"shell\open\command", throwOnMissingSubKey: false);
                    applicationKey.DeleteSubKeyTree("shell", throwOnMissingSubKey: false);
                }

                if (string.Equals(applicationKey.GetValue("FriendlyAppName") as string, "GTFO Level Editor", StringComparison.Ordinal))
                {
                    applicationKey.DeleteValue("FriendlyAppName", throwOnMissingValue: false);
                }

                if (applicationKey.ValueCount == 0 && applicationKey.SubKeyCount == 0)
                {
                    classesRoot.DeleteSubKeyTree($@"Applications\{ApplicationName}", throwOnMissingSubKey: false);
                }
            }
        }

        NotifyShell();
    }

    private static void NotifyShell()
    {
        try
        {
            SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero);
        }
        catch (DllNotFoundException)
        {
        }
        catch (EntryPointNotFoundException)
        {
        }
    }

    [DllImport("shell32.dll")]
    private static extern void SHChangeNotify(uint eventId, uint flags, IntPtr item1, IntPtr item2);
}