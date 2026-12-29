using System;
using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace GTFO_GUIEditor.Views.Dialogs;

public enum UpdateDialogMode
{
    Prompt,
    Downloading,
    ReadyToInstall,
    Error
}

public partial class UpdateDialog : Window, INotifyPropertyChanged
{
    private UpdateDialogMode _mode;
    private int _progress;
    private string _errorMessage = string.Empty;
    private bool _allowClose;

    public new event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler? CancelRequested;

    public string Version { get; }
    public UpdateDialogMode Mode
    {
        get => _mode;
        private set
        {
            if (_mode == value)
            {
                return;
            }

            _mode = value;
            OnPropertyChanged(nameof(IsPrompt));
            OnPropertyChanged(nameof(IsDownloading));
            OnPropertyChanged(nameof(IsReadyToInstall));
            OnPropertyChanged(nameof(IsError));
            OnPropertyChanged(nameof(WindowTitle));
        }
    }

    public int Progress
    {
        get => _progress;
        private set
        {
            _progress = value;
            OnPropertyChanged(nameof(Progress));
            OnPropertyChanged(nameof(ProgressText));
        }
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            _errorMessage = value;
            OnPropertyChanged(nameof(ErrorMessage));
        }
    }

    public bool IsPrompt => Mode == UpdateDialogMode.Prompt;
    public bool IsDownloading => Mode == UpdateDialogMode.Downloading;
    public bool IsReadyToInstall => Mode == UpdateDialogMode.ReadyToInstall;
    public bool IsError => Mode == UpdateDialogMode.Error;
    public string WindowTitle => IsError ? "Update Failed" : "Software Update";
    public string ProgressText => $"Downloading update… {Progress}%";

    public UpdateDialog() : this(UpdateDialogMode.Prompt, string.Empty)
    {
    }

    public UpdateDialog(UpdateDialogMode mode, string version)
    {
        Mode = mode;
        Version = version;
        DataContext = this;
        InitializeComponent();
        Closing += OnClosing;
    }

    public void SetProgress(int progress)
    {
        Dispatcher.UIThread.Post(() => Progress = Math.Clamp(progress, 0, 100));
    }

    public void ShowError(string message)
    {
        Dispatcher.UIThread.Post(() =>
        {
            ErrorMessage = message;
            Mode = UpdateDialogMode.Error;
        });
    }

    private void UpdateNow_Click(object? sender, RoutedEventArgs e) => Close(true);
    private void Later_Click(object? sender, RoutedEventArgs e) => Close(false);
    private void Restart_Click(object? sender, RoutedEventArgs e) => Close(true);
    private void Close_Click(object? sender, RoutedEventArgs e) => Close(false);
    private void CancelDownload_Click(object? sender, RoutedEventArgs e) => CancelRequested?.Invoke(this, EventArgs.Empty);

    public void CloseFromOwner(bool? result)
    {
        _allowClose = true;
        Close(result);
    }

    private void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        if (IsDownloading && !_allowClose)
        {
            e.Cancel = true;
            CancelRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnPropertyChanged(string propertyName) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}