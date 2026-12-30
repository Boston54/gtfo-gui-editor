using Avalonia.Controls;
using GTFO_GUIEditor.Views.Dialogs;
using GTFO_GUIEditor.ViewModels;
using GTFO_GUIEditor.Services;
using Velopack;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace GTFO_GUIEditor;

public partial class MainWindow : Window
{
    private bool _allowClose;
    private bool _isPromptingForUnsavedChanges;
    private bool _isCheckingForUpdates;
    private readonly UpdateService _updateService = new();

    public MainWindow() : this(null)
    {
    }

    public MainWindow(string? startupRundownFile)
    {
        DataContext = new MainWindowViewModel(autoReopenLastRundown: string.IsNullOrWhiteSpace(startupRundownFile));
        InitializeComponent();
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.ApplyWindowDisplayMode(this);
            viewModel.CheckForUpdatesRequested += OnCheckForUpdatesRequested;
            if (!string.IsNullOrWhiteSpace(startupRundownFile))
            {
                viewModel.TryOpenStartupProject(startupRundownFile);
            }
        }
        Closing += OnWindowClosing;
        Opened += OnWindowOpened;
    }

    private void OnWindowOpened(object? sender, EventArgs e)
    {
        _ = CheckForUpdatesAsync(manual: false);
    }

    private void OnCheckForUpdatesRequested(object? sender, EventArgs e)
    {
        _ = CheckForUpdatesAsync(manual: true);
    }

    private async Task CheckForUpdatesAsync(bool manual)
    {
        if (_isCheckingForUpdates || DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        if (!_updateService.IsInstalled)
        {
            if (manual)
            {
                viewModel.StatusMessage = _updateService.InitializationError == null
                    ? "Automatic updates are available only in the installed application."
                    : $"Unable to initialize updates: {_updateService.InitializationError.Message}";
            }
            return;
        }

        _isCheckingForUpdates = true;
        try
        {
            UpdateInfo? update = await _updateService.CheckForUpdatesAsync();
            if (update == null)
            {
                if (manual)
                {
                    viewModel.StatusMessage = "You are up to date.";
                }
                return;
            }

            await PromptToUpdateAsync(update, viewModel);
        }
        catch (Exception ex)
        {
            if (manual)
            {
                viewModel.StatusMessage = $"Unable to check for updates: {ex.Message}";
            }
        }
        finally
        {
            _isCheckingForUpdates = false;
        }
    }

    private async Task PromptToUpdateAsync(UpdateInfo update, MainWindowViewModel viewModel)
    {
        string version = update.TargetFullRelease.Version.ToString();
        var prompt = new UpdateDialog(UpdateDialogMode.Prompt, version);
        if (await prompt.ShowDialog<bool?>(this) != true)
        {
            return;
        }

        var progressDialog = new UpdateDialog(UpdateDialogMode.Downloading, version);
        var progressDialogTask = progressDialog.ShowDialog<bool?>(this);
        using var cancellation = new CancellationTokenSource();
        progressDialog.CancelRequested += (_, _) => cancellation.Cancel();

        try
        {
            await _updateService.DownloadUpdatesAsync(update, progressDialog.SetProgress, cancellation.Token);
            cancellation.Token.ThrowIfCancellationRequested();
            progressDialog.CloseFromOwner(true);
            await progressDialogTask;
        }
        catch (OperationCanceledException)
        {
            progressDialog.CloseFromOwner(false);
            await progressDialogTask;
            viewModel.StatusMessage = "Update download cancelled.";
            return;
        }
        catch (Exception ex)
        {
            progressDialog.ShowError(ex.Message);
            await progressDialogTask;
            viewModel.StatusMessage = $"Unable to download update: {ex.Message}";
            return;
        }

        var installPrompt = new UpdateDialog(UpdateDialogMode.ReadyToInstall, version);
        if (await installPrompt.ShowDialog<bool?>(this) != true)
        {
            return;
        }

        if (!await ConfirmUnsavedChangesAsync(viewModel, "You have unsaved changes. Save before restarting to install the update?"))
        {
            return;
        }

        string[]? restartArguments = !string.IsNullOrWhiteSpace(viewModel.CurrentFilePath) &&
                                     string.Equals(Path.GetExtension(viewModel.CurrentFilePath), ".rundown", StringComparison.OrdinalIgnoreCase)
            ? new[] { viewModel.CurrentFilePath }
            : null;
        _updateService.ApplyUpdatesAndRestart(update, restartArguments);
    }

    private async void OnWindowClosing(object? sender, WindowClosingEventArgs e)
    {
        e.Cancel = true;

        if (_allowClose || DataContext is not MainWindowViewModel viewModel || !viewModel.HasUnsavedChanges)
        {
            e.Cancel = false;
            return;
        }

        if (_isPromptingForUnsavedChanges)
        {
            return;
        }

        // async void event handler: every exception must be handled here or it terminates the app.
        _isPromptingForUnsavedChanges = true;
        bool confirmed;
        try
        {
            confirmed = await ConfirmUnsavedChangesAsync(viewModel, "You have unsaved changes. Save before closing?");
        }
        catch (Exception ex)
        {
            AppLog.Error("Failed to save before closing.", ex);
            viewModel.StatusMessage = $"Could not save before closing: {ex.Message}";
            return;
        }
        finally
        {
            _isPromptingForUnsavedChanges = false;
        }

        if (!confirmed)
        {
            return;
        }

        _allowClose = true;
        Close();
    }

    private async Task<bool> ConfirmUnsavedChangesAsync(MainWindowViewModel viewModel, string message)
    {
        if (!viewModel.HasUnsavedChanges)
        {
            return true;
        }

        var dialog = new UnsavedChangesDialog(message);
        bool? result = await dialog.ShowDialog<bool?>(this);
        if (result == null)
        {
            return false;
        }

        if (result == true)
        {
            await viewModel.SaveRundownAsync();
            return !viewModel.HasUnsavedChanges;
        }

        return true;
    }
}
