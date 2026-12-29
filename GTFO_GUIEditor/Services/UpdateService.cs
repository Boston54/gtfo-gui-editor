using System;
using System.Threading;
using System.Threading.Tasks;
using Velopack;
using Velopack.Sources;

namespace GTFO_GUIEditor.Services;

public sealed class UpdateService
{
    private const string RepositoryUrl = "https://github.com/Boston54/gtfo-gui-editor";
    private readonly UpdateManager? _manager;

    public Exception? InitializationError { get; }
    public bool IsInstalled => _manager?.IsInstalled ?? false;
    public string? CurrentVersion => _manager?.CurrentVersion?.ToString();

    public UpdateService()
    {
        try
        {
            _manager = new UpdateManager(new GithubSource(RepositoryUrl, accessToken: null, prerelease: false));
        }
        catch (Exception ex)
        {
            InitializationError = ex;
        }
    }

    public Task<UpdateInfo?> CheckForUpdatesAsync()
    {
        if (_manager == null)
        {
            throw new InvalidOperationException("The update service could not be initialized.", InitializationError);
        }

        return _manager.CheckForUpdatesAsync();
    }

    public Task DownloadUpdatesAsync(UpdateInfo update, Action<int> progress, CancellationToken cancellationToken)
    {
        if (_manager == null)
        {
            throw new InvalidOperationException("The update service could not be initialized.", InitializationError);
        }

        return _manager.DownloadUpdatesAsync(update, progress, cancellationToken);
    }

    public void ApplyUpdatesAndRestart(UpdateInfo update, string[]? restartArguments)
    {
        if (_manager == null)
        {
            throw new InvalidOperationException("The update service could not be initialized.", InitializationError);
        }

        _manager.ApplyUpdatesAndRestart(update.TargetFullRelease, restartArguments);
    }
}