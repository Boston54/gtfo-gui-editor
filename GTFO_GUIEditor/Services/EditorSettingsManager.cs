using System;
using System.ComponentModel;
using System.IO;
using System.Text.Json;
using System.Threading;
using Avalonia.Threading;
using GTFO_GUIEditor.Models;

namespace GTFO_GUIEditor.Services;

public class EditorSettingsManager
{
    private static readonly Lazy<EditorSettingsManager> _lazyInstance = new(() => new EditorSettingsManager());
    public static EditorSettingsManager Instance => _lazyInstance.Value;

    /// <summary>Delay used to coalesce bursts of setting changes (e.g. slider drags) into a single write.</summary>
    private static readonly TimeSpan AutoSaveDelay = TimeSpan.FromMilliseconds(500);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static string? CustomSettingsConfigPath { get; set; }

    public static string SettingsConfigPath =>
        !string.IsNullOrWhiteSpace(CustomSettingsConfigPath)
            ? CustomSettingsConfigPath
            : AppPaths.GetUserDataFile("settings.json");

    private readonly object _saveSync = new();
    private Timer? _autoSaveTimer;
    private bool _savePending;
    private EditorSettings _settings;

    public EditorSettings Settings => _settings;

    public EditorSettingsManager()
    {
        _settings = LoadSettingsInternal();
        _settings.Appearance.PropertyChanged += OnSettingsPropertyChanged;
        _settings.General.PropertyChanged += OnSettingsPropertyChanged;
    }

    public void ReloadSettings()
    {
        FlushPendingSave();
        _settings.Appearance.PropertyChanged -= OnSettingsPropertyChanged;
        _settings.General.PropertyChanged -= OnSettingsPropertyChanged;
        _settings = LoadSettingsInternal();
        _settings.Appearance.PropertyChanged += OnSettingsPropertyChanged;
        _settings.General.PropertyChanged += OnSettingsPropertyChanged;
    }

    private static EditorSettings LoadSettingsInternal()
    {
        string path = SettingsConfigPath;
        try
        {
            if (File.Exists(path))
            {
                string json = File.ReadAllText(path);
                var loaded = JsonSerializer.Deserialize<EditorSettings>(json, JsonOptions);
                if (loaded != null)
                {
                    return loaded;
                }
            }
        }
        catch (JsonException ex)
        {
            AppLog.Warn($"Settings file '{path}' is corrupt; using defaults.", ex);
            PreserveCorruptFile(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            AppLog.Warn($"Could not read settings file '{path}'; using defaults.", ex);
        }

        return new EditorSettings();
    }

    private static void PreserveCorruptFile(string path)
    {
        try
        {
            File.Copy(path, path + ".corrupt", overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            AppLog.Warn($"Could not back up corrupt settings file '{path}'.", ex);
        }
    }

    /// <summary>Writes the current settings to disk immediately, cancelling any pending auto-save.</summary>
    public void SaveSettings()
    {
        lock (_saveSync)
        {
            _savePending = false;
            _autoSaveTimer?.Dispose();
            _autoSaveTimer = null;
        }

        string path = SettingsConfigPath;
        try
        {
            string json = JsonSerializer.Serialize(_settings, JsonOptions);
            SafeFile.WriteAllText(path, json);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            AppLog.Error($"Failed to save settings to '{path}'.", ex);
        }
    }

    /// <summary>Saves immediately if an auto-save is scheduled. Call before shutdown.</summary>
    public void FlushPendingSave()
    {
        bool pending;
        lock (_saveSync)
        {
            pending = _savePending;
        }

        if (pending)
        {
            SaveSettings();
        }
    }

    private void OnSettingsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        lock (_saveSync)
        {
            _savePending = true;
            if (_autoSaveTimer == null)
            {
                _autoSaveTimer = new Timer(OnAutoSaveTimerElapsed, null, AutoSaveDelay, Timeout.InfiniteTimeSpan);
            }
            else
            {
                _autoSaveTimer.Change(AutoSaveDelay, Timeout.InfiniteTimeSpan);
            }
        }
    }

    private void OnAutoSaveTimerElapsed(object? state)
    {
        // Serialize on the UI thread so the settings graph is not read while it is being edited.
        Dispatcher.UIThread.Post(FlushPendingSave);
    }
}
