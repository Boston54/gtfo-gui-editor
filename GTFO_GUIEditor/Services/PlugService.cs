using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Avalonia.Media.Imaging;
using GTFO_GUIEditor.Models;

namespace GTFO_GUIEditor.Services;

public static class PlugService
{
    private static readonly ConcurrentDictionary<string, Bitmap?> BitmapCache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentDictionary<string, string?> ImagePathCache = new(StringComparer.OrdinalIgnoreCase);
    private static List<PlugOption>? _cachedPlugs;
    private static readonly object LockObj = new();

    public static string GetPlugsDirectory()
    {
        string[] candidates =
        {
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "Vanilla", "Plugs"),
            Path.Combine(Directory.GetCurrentDirectory(), "Data", "Vanilla", "Plugs"),
            Path.Combine(Directory.GetCurrentDirectory(), "GTFO_GUIEditor", "Data", "Vanilla", "Plugs")
        };

        foreach (var candidate in candidates)
        {
            if (Directory.Exists(candidate) && (File.Exists(Path.Combine(candidate, "plugs.json")) || Directory.Exists(Path.Combine(candidate, "Images"))))
            {
                return candidate;
            }
        }

        var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        while (dir != null)
        {
            string candidateProject = Path.Combine(dir.FullName, "GTFO_GUIEditor", "Data", "Vanilla", "Plugs");
            if (Directory.Exists(candidateProject)) return candidateProject;

            string candidateVanilla = Path.Combine(dir.FullName, "Data", "Vanilla", "Plugs");
            if (Directory.Exists(candidateVanilla)) return candidateVanilla;

            dir = dir.Parent;
        }

        return candidates[0];
    }

    public static string? FindPlugsJsonFile()
    {
        string plugDir = GetPlugsDirectory();
        string direct = Path.Combine(plugDir, "plugs.json");
        if (File.Exists(direct)) return direct;

        string[] candidates =
        {
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "Vanilla", "Plugs", "plugs.json"),
            Path.Combine(Directory.GetCurrentDirectory(), "Data", "Vanilla", "Plugs", "plugs.json"),
            Path.Combine(Directory.GetCurrentDirectory(), "GTFO_GUIEditor", "Data", "Vanilla", "Plugs", "plugs.json")
        };

        return candidates.FirstOrDefault(File.Exists);
    }

    public static string? FindImageFile(string? imageName)
    {
        if (string.IsNullOrWhiteSpace(imageName)) return null;

        if (ImagePathCache.TryGetValue(imageName, out var cached))
        {
            return cached;
        }

        string plugDir = GetPlugsDirectory();
        string imgDir = Path.Combine(plugDir, "Images");
        if (Directory.Exists(imgDir))
        {
            string direct = Path.Combine(imgDir, imageName);
            if (File.Exists(direct))
            {
                ImagePathCache[imageName] = direct;
                return direct;
            }

            // Case-insensitive / extension fallback
            var match = Directory.EnumerateFiles(imgDir)
                .FirstOrDefault(f => string.Equals(Path.GetFileName(f), imageName, StringComparison.OrdinalIgnoreCase)
                                  || string.Equals(Path.GetFileNameWithoutExtension(f), Path.GetFileNameWithoutExtension(imageName), StringComparison.OrdinalIgnoreCase));
            if (match != null)
            {
                ImagePathCache[imageName] = match;
                return match;
            }
        }

        ImagePathCache[imageName] = null;
        return null;
    }

    public static Bitmap? LoadImageBitmap(string? imageName)
    {
        if (string.IsNullOrWhiteSpace(imageName)) return null;

        if (BitmapCache.TryGetValue(imageName, out var cached))
        {
            return cached;
        }

        string? filePath = FindImageFile(imageName);
        if (filePath != null && File.Exists(filePath))
        {
            try
            {
                var bmp = new Bitmap(filePath);
                BitmapCache[imageName] = bmp;
                return bmp;
            }
            catch (Exception ex)
            {
                // Ignore load failure (Avalonia bitmap decoding exceptions are undocumented); cached as null so this logs once per image.
                AppLog.Warn($"Failed to load plug image '{filePath}'.", ex);
            }
        }

        BitmapCache[imageName] = null;
        return null;
    }

    public static PlugOption CreateVanillaOption() => new()
    {
        Complex = "Vanilla",
        PrefabName = string.Empty,
        DisplayName = "Vanilla",
        ImageName = string.Empty,
        IsVanilla = true
    };

    public static List<PlugOption> LoadPlugs()
    {
        if (_cachedPlugs != null) return _cachedPlugs;

        lock (LockObj)
        {
            if (_cachedPlugs != null) return _cachedPlugs;

            var list = new List<PlugOption>();
            string? jsonFile = FindPlugsJsonFile();
            if (jsonFile != null && File.Exists(jsonFile))
            {
                try
                {
                    string json = File.ReadAllText(jsonFile);
                    using var doc = JsonDocument.Parse(json);
                    var root = doc.RootElement;

                    foreach (var complexProp in root.EnumerateObject())
                    {
                        string complexRaw = complexProp.Name;
                        string complexName = complexRaw.ToLowerInvariant() switch
                        {
                            "mining" => "Mining",
                            "tech" => "Tech",
                            "floodways" => "Gardens",
                            "gardens" => "Gardens",
                            _ => char.ToUpperInvariant(complexRaw[0]) + complexRaw.Substring(1)
                        };

                        foreach (var plugProp in complexProp.Value.EnumerateObject())
                        {
                            string imageName = plugProp.Name;
                            string prefabName = Path.GetFileNameWithoutExtension(imageName);

                            bool isDestroyed = false;
                            bool isOpen = false;
                            bool hasNavmesh = false;
                            string? notes = null;
                            string? path = null;

                            if (plugProp.Value.TryGetProperty("is_destroyed_gate", out var dg))
                                isDestroyed = dg.GetBoolean();
                            if (plugProp.Value.TryGetProperty("is_open", out var io))
                                isOpen = io.GetBoolean();
                            if (plugProp.Value.TryGetProperty("has_navmesh_issues", out var hn))
                                hasNavmesh = hn.GetBoolean();
                            if (plugProp.Value.TryGetProperty("notes", out var nt))
                                notes = nt.GetString();
                            if (plugProp.Value.TryGetProperty("path", out var pt))
                                path = pt.GetString();

                            list.Add(new PlugOption
                            {
                                Complex = complexName,
                                PrefabName = prefabName,
                                DisplayName = prefabName,
                                ImageName = imageName,
                                IsDestroyedGate = isDestroyed,
                                IsOpen = isOpen,
                                HasNavmeshIssues = hasNavmesh,
                                Notes = notes,
                                Path = path ?? string.Empty,
                                IsVanilla = false
                            });
                        }
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or IndexOutOfRangeException)
                {
                    // Ignore malformed json
                    AppLog.Warn($"Failed to load plugs definition '{jsonFile}'.", ex);
                }
            }

            _cachedPlugs = list;
            return list;
        }
    }

    public static string GetPlugPath(string? plugPrefabOrPath)
    {
        if (string.IsNullOrWhiteSpace(plugPrefabOrPath) ||
            string.Equals(plugPrefabOrPath, "Vanilla", StringComparison.OrdinalIgnoreCase))
        {
            return string.Empty;
        }

        if (plugPrefabOrPath.Contains("/") || plugPrefabOrPath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
        {
            return plugPrefabOrPath;
        }

        var plugs = LoadPlugs();
        var match = plugs.FirstOrDefault(p =>
            string.Equals(p.PrefabName, plugPrefabOrPath, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(p.ImageName, plugPrefabOrPath, StringComparison.OrdinalIgnoreCase));

        if (match != null)
        {
            if (!string.IsNullOrWhiteSpace(match.Path))
            {
                return match.Path;
            }

            return string.Empty;
        }

        return string.Empty;
    }

    public static string? ResolvePlugPrefabName(string? rawPathOrName)
    {
        if (string.IsNullOrWhiteSpace(rawPathOrName) ||
            string.Equals(rawPathOrName, "Vanilla", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var plugs = LoadPlugs();
        // 1. Direct match with Path, PrefabName, or ImageName
        var match = plugs.FirstOrDefault(p =>
            (!string.IsNullOrWhiteSpace(p.Path) && string.Equals(p.Path, rawPathOrName, StringComparison.OrdinalIgnoreCase)) ||
            string.Equals(p.PrefabName, rawPathOrName, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(p.ImageName, rawPathOrName, StringComparison.OrdinalIgnoreCase));

        if (match != null)
        {
            return match.PrefabName;
        }

        // 2. Try match using filename without extension
        string fileName = Path.GetFileNameWithoutExtension(rawPathOrName);
        if (!string.IsNullOrWhiteSpace(fileName))
        {
            var fileMatch = plugs.FirstOrDefault(p =>
                string.Equals(p.PrefabName, fileName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(p.ImageName, fileName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(Path.GetFileNameWithoutExtension(p.ImageName), fileName, StringComparison.OrdinalIgnoreCase));

            if (fileMatch != null)
            {
                return fileMatch.PrefabName;
            }

            return fileName;
        }

        return rawPathOrName;
    }

    public static string? GetPlugComplex(string? plugPrefabOrPath)
    {
        if (string.IsNullOrWhiteSpace(plugPrefabOrPath) ||
            string.Equals(plugPrefabOrPath, "Vanilla", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var plugs = LoadPlugs();
        var match = plugs.FirstOrDefault(p =>
            (!string.IsNullOrWhiteSpace(p.Path) && string.Equals(p.Path, plugPrefabOrPath, StringComparison.OrdinalIgnoreCase)) ||
            string.Equals(p.PrefabName, plugPrefabOrPath, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(p.ImageName, plugPrefabOrPath, StringComparison.OrdinalIgnoreCase));

        if (match == null)
        {
            string fileName = Path.GetFileNameWithoutExtension(plugPrefabOrPath);
            match = plugs.FirstOrDefault(p =>
                string.Equals(p.PrefabName, fileName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(Path.GetFileNameWithoutExtension(p.ImageName), fileName, StringComparison.OrdinalIgnoreCase));
        }

        return match?.Complex;
    }
}
