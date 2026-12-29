using System;
using System.IO;

namespace GTFO_GUIEditor.Services;

public static class StartupArguments
{
    public static string? SelectRundownFile(string[]? args)
    {
        if (args == null)
        {
            return null;
        }

        foreach (string argument in args)
        {
            if (string.IsNullOrWhiteSpace(argument) || argument.StartsWith("--", StringComparison.Ordinal))
            {
                continue;
            }

            if (string.Equals(Path.GetExtension(argument), ".rundown", StringComparison.OrdinalIgnoreCase) && File.Exists(argument))
            {
                return argument;
            }
        }

        return null;
    }
}