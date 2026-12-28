using Diginsight.SmartDocs.Web.Shared.Navigation;
using Diginsight.SmartDocs.Web.Shared.Rendering;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.SignalR.Client;

namespace Diginsight.SmartDocs.Web.Client;

/// <summary>
/// WASM client for the navigation hub (<see cref="NavHubContract.Route"/>). It forwards
/// changed Markdown keys to the article cache and publishes folder and visibility updates
/// to navigation subscribers.
/// </summary>
public sealed class NavHubClient(NavigationManager nav, ArticlePreviewCache previews) : IAsyncDisposable
{
    private HubConnection? _connection;

    /// <summary>Raised when the server pushes updated folder aggregates after a content change.</summary>
    public event Action<IReadOnlyList<FolderRecord>>? MetadataChanged;

    /// <summary>Raised once the server's startup warm-up has computed the root counts.</summary>
    public event Action<IReadOnlyList<FolderRecord>>? CountsReady;

    /// <summary>Raised when a visible metadata scope changed and the view must be refreshed.</summary>
    public event Action? RefreshRequired;

    /// <summary>Raised with the space ids currently visible to this connection.</summary>
    public event Action<IReadOnlyList<string>>? VisibleSpaces;

    /// <summary>Raised after the connection is re-established, so consumers can re-sync missed changes.</summary>
    public event Action? Reconnected;
    public event Action? ConnectionLost;
    public bool IsConnected => _connection?.State == HubConnectionState.Connected;

    /// <summary>Builds the connection (auto-reconnect) and starts it. Idempotent.</summary>
    public async Task StartAsync()
    {
        if (_connection is not null)
        {
            return;
        }

        _connection = new HubConnectionBuilder()
            .WithUrl(nav.ToAbsoluteUri(NavHubContract.Route))
            .WithAutomaticReconnect()
            .Build();

        _connection.On<IReadOnlyList<FolderRecord>>(
            NavHubContract.MetadataChanged, records => MetadataChanged?.Invoke(records));
        _connection.On<string>(NavHubContract.ArticleChanged, previews.NotifySourceChanged);
        _connection.On<IReadOnlyList<FolderRecord>>(
            NavHubContract.CountsReady, records => CountsReady?.Invoke(records));
        _connection.On(NavHubContract.RefreshRequired, () => RefreshRequired?.Invoke());
        _connection.On<IReadOnlyList<string>>(
            NavHubContract.VisibleSpaces, spaces => VisibleSpaces?.Invoke(spaces));
        _connection.Reconnected += _ =>
        {
            Reconnected?.Invoke();
            return Task.CompletedTask;
        };
        _connection.Reconnecting += _ => { ConnectionLost?.Invoke(); return Task.CompletedTask; };
        _connection.Closed += _ => { ConnectionLost?.Invoke(); return Task.CompletedTask; };

        try
        {
            await _connection.StartAsync();
        }
        catch
        {
            // Best-effort: the app still works via the initial nav fetch; a later reconnect retries.
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }
    }
}
