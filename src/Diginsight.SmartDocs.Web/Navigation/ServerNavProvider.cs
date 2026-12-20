using Diginsight.Diagnostics;
using Diginsight.SmartDocs.Web.Authorization;
using Diginsight.SmartDocs.Web.Shared.Navigation;
using Microsoft.Extensions.Logging;

namespace Diginsight.SmartDocs.Web.Navigation;

/// <summary>
/// Server-side <see cref="INavProvider"/> — builds levels in-process (used during prerender). Every
/// level, record and index it returns is filtered for the request's reader before it reaches the
/// prerendered page or the bootstrap state the browser hydrates from.
/// </summary>
public sealed class ServerNavProvider(
    INavBuilder builder,
    ReaderAccess reader,
    NavigationBootstrapState bootstrap,
    ILogger<ServerNavProvider> logger) : INavProvider
{
    public async Task<IReadOnlyList<NavChild>> GetChildrenAsync(string prefix, CancellationToken ct = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { prefix });

        IReadOnlyList<NavChild> level = NavRules.WithoutEmptySections(
            await reader.FilterLevelAsync(await builder.GetChildrenAsync(prefix, ct), ct));
        FolderRecord[] records = await reader.ProjectLevelFoldersAsync(prefix, level, ct);
        bootstrap.SetFolderRecords(records);
        bootstrap.SetLevel(prefix, level);
        return level;
    }

    public async Task<FolderArticleStats?> GetTotalAsync(CancellationToken ct = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        FolderRecord root = await reader.GetFolderAsync(string.Empty, ct);
        bootstrap.SetFolderRecords([root]);
        return new FolderArticleStats(root.ArticleCount, root.LatestArticleUtc, null, root.Coverage);
    }

    public async Task<FolderRecord?> GetFolderAsync(string prefix, CancellationToken ct = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { prefix });

        return bootstrap.FolderRecords.TryGetValue((prefix ?? string.Empty).Replace('\\', '/').Trim('/'), out FolderRecord? record)
            ? record
            : await reader.GetFolderAsync(prefix, ct);
    }

    public async Task<IReadOnlyList<NavLeaf>> GetIndexAsync(CancellationToken ct = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        return await reader.FilterIndexAsync(await builder.GetIndexAsync(ct), ct);
    }
}
