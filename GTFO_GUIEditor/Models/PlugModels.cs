using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using Avalonia.Media.Imaging;
using GTFO_GUIEditor.Services;

namespace GTFO_GUIEditor.Models;

public class PlugDataEntry
{
    [JsonPropertyName("is_destroyed_gate")]
    public bool IsDestroyedGate { get; set; }

    [JsonPropertyName("is_open")]
    public bool IsOpen { get; set; }

    [JsonPropertyName("has_navmesh_issues")]
    public bool HasNavmeshIssues { get; set; }

    [JsonPropertyName("notes")]
    public string? Notes { get; set; }

    [JsonPropertyName("path")]
    public string? Path { get; set; }
}

public class PlugOption : INotifyPropertyChanged
{
    private Bitmap? _imageBitmap;
    private bool _imageAttempted;

    public string Complex { get; set; } = string.Empty; // "Mining", "Tech", "Gardens"
    public string PrefabName { get; set; } = string.Empty; // e.g. "env_plug_8mheight_elev12m_mining_with_gate_02"
    public string DisplayName { get; set; } = string.Empty;
    public string ImageName { get; set; } = string.Empty; // e.g. "env_plug_8mheight_elev12m_mining_with_gate_02.PNG"
    public bool IsDestroyedGate { get; set; }
    public bool IsOpen { get; set; }
    public bool HasNavmeshIssues { get; set; }
    public string? Notes { get; set; }
    public string Path { get; set; } = string.Empty;
    public bool IsVanilla { get; set; }

    public Bitmap? ImageBitmap
    {
        get
        {
            if (_imageBitmap == null && !_imageAttempted && !string.IsNullOrWhiteSpace(ImageName))
            {
                _imageAttempted = true;
                _imageBitmap = PlugService.LoadImageBitmap(ImageName);
                if (_imageBitmap != null)
                {
                    OnPropertyChanged(nameof(HasImageBitmap));
                }
            }
            return _imageBitmap;
        }
        set
        {
            _imageBitmap = value;
            _imageAttempted = true;
            OnPropertyChanged(nameof(ImageBitmap));
            OnPropertyChanged(nameof(HasImageBitmap));
        }
    }

    public bool HasImage => !string.IsNullOrWhiteSpace(ImageName);
    public bool HasImageBitmap => ImageBitmap != null;
    public bool HasNotes => !string.IsNullOrWhiteSpace(Notes);

    public string StatusSummary
    {
        get
        {
            if (IsVanilla) return "Vanilla (Default)";
            var parts = new List<string>();
            if (IsDestroyedGate) parts.Add("Destroyed Gate");
            if (IsOpen) parts.Add("Open Room Divider");
            if (!IsDestroyedGate && !IsOpen) parts.Add("Closed Door");
            return parts.Count > 0 ? string.Join(", ", parts) : "Normal";
        }
    }

    public string TypeSummary => IsVanilla ? "Vanilla (Default)" : "Override Prefab";
    public string OverrideStatusText => IsVanilla ? "Default vanilla plug generation (no override)" : $"Plug Override: {PrefabName}";

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
