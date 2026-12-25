using System.Collections.Concurrent;
using System.Threading.Channels;
using Diginsight.Diagnostics;
using Diginsight.SmartDocs.Web.Shared.Sites;

namespace Diginsight.SmartDocs.Web.Navigation;

/// <summary>
/// Local-development counterpart of the publish pipeline's invalidation call: watches the content
/// folder of every FileSystem space that sets <c>FileSystem:WatchForChanges</c> and reports each
/// changed path to <see cref="ContentChangeNotifier"/>. Deployed spaces read from Blob Storage, where
/// the publish workflow sends the same notification after an upload, so nothing is watched there.
/// </summary>
public sealed class FileSystemContentWatcher(
    SpaceRegistry spaces,
    IWebHostEnvironment environment,
    ContentChangeNotifier notifier,
    ILogger<FileSystemContentWatcher> logger,
    FileSystemWatchState? status = null) : BackgroundService
{
    // Editors save in bursts (temp file, rename, attribute touch). One quiet interval coalesces a
    // burst into one notification without delaying a single save noticeably.
    private static readonly TimeSpan Quiet = TimeSpan.FromMilliseconds(250);

    private readonly Channel<string?> changes = Channel.CreateUnbounded<string?>(
        new UnboundedChannelOptions { SingleReader = true });
    private readonly List<FileSystemWatcher> watchers = [];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Stamping a large content tree must not hold up host startup.
        await Task.Yield();

        foreach (SpaceOptions space in spaces.All)
        {
            if (!string.Equals(space.Source, "FileSystem", StringComparison.OrdinalIgnoreCase) ||
                !space.FileSystem.WatchForChanges)
            {
                continue;
            }

            string root = Path.GetFullPath(Path.Combine(environment.ContentRootPath, space.FileSystem.RootPath));
            if (!Directory.Exists(root))
            {
                logger.LogWarning("Space '{SpaceId}' content root '{Root}' does not exist; not watching it.", space.Id, root);
                continue;
            }

            watchers.Add(Watch(space, root));
            logger.LogInformation("Watching space '{SpaceId}' content at '{Root}' for changes.", space.Id, root);
        }

        if (watchers.Count == 0)
        {
            return;
        }

        var batch = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            while (await changes.Reader.WaitToReadAsync(stoppingToken))
            {
                bool everything = false;
                do
                {
                    while (changes.Reader.TryRead(out string? path))
                    {
                        everything |= path is null;
                        if (path is not null)
                        {
                            batch.Add(path);
                        }
                    }
                    await Task.Delay(Quiet, stoppingToken);
                }
                while (changes.Reader.TryPeek(out _));

                try
                {
                    using var activity = Observability.ActivitySource.StartMethodActivity(
                        logger, () => new { everything, pathCount = batch.Count });

                    logger.LogInformation(
                        "Content changed on disk: {Scope}.",
                        everything ? "everything (watcher overflow)" : string.Join(", ", batch.Take(20)));
                    await notifier.NotifyAsync(everything ? null : batch);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogWarning(ex, "Could not apply a content change detected on disk.");
                }
                batch.Clear();
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    public override void Dispose()
    {
        foreach (FileSystemWatcher watcher in watchers)
        {
            watcher.Dispose();
        }
        base.Dispose();
    }

    private FileSystemWatcher Watch(SpaceOptions space, string root)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(
            logger, () => new { spaceId = space.Id, root });

        string mount = space.NormalizedRouteBase.Trim('/');
        var watcher = new FileSystemWatcher(root)
        {
            IncludeSubdirectories = true,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName |
                NotifyFilters.LastWrite | NotifyFilters.Size,
            InternalBufferSize = 64 * 1024,
        };

        // Scanners, indexers and timestamp tools raise Changed for files whose content never moved.
        // Remembering each file's write time and size lets those events pass without an eviction.
        ConcurrentDictionary<string, FileStamp> stamps = Snapshot(root, space.FileSystem.SkipReparsePoints);

        watcher.Created += (_, e) =>
        {
            if (ContentPath(e.FullPath) is { } path)
            {
                Remember(e.FullPath);
                Report(path);
            }
        };
        watcher.Deleted += (_, e) =>
        {
            stamps.TryRemove(e.FullPath, out FileStamp _);
            if (ContentPath(e.FullPath) is { } path)
            {
                Report(path);
            }
        };
        watcher.Changed += (_, e) =>
        {
            // A folder's own write time moves whenever an entry inside it changes; that entry is
            // reported by itself, so the folder event would only widen the eviction to the branch.
            if (ContentPath(e.FullPath) is not { } path || Directory.Exists(e.FullPath))
            {
                return;
            }

            FileStamp? current = StampOf(e.FullPath);
            if (current is { } stamp && stamps.TryGetValue(e.FullPath, out FileStamp known) && known == stamp)
            {
                return;
            }

            Remember(e.FullPath);
            Report(path);
        };
        watcher.Renamed += (_, e) =>
        {
            stamps.TryRemove(e.OldFullPath, out FileStamp _);
            if (ContentPath(e.OldFullPath) is { } oldPath)
            {
                Report(oldPath);
            }
            if (ContentPath(e.FullPath) is { } newPath)
            {
                Remember(e.FullPath);
                Report(newPath);
            }
        };
        watcher.Error += (_, e) =>
        {
            if (e.GetException() is not InternalBufferOverflowException) status?.Stop(space.Id);
            logger.LogWarning(e.GetException(), "Watcher for space '{SpaceId}' lost events; flushing all content.", space.Id);
            changes.Writer.TryWrite(null);
        };
        watcher.EnableRaisingEvents = true;
        status?.Start(space.Id);
        return watcher;

        string? ContentPath(string fullPath)
        {
            string relative = Path.GetRelativePath(root, fullPath).Replace('\\', '/').Trim('/');
            if (relative.Length == 0 || relative.StartsWith("..", StringComparison.Ordinal) ||
                relative.Split('/').Any(static segment => segment.StartsWith('.')))
            {
                // Outside the root, or inside a hidden folder such as .git or .vs: never content.
                return null;
            }

            return mount.Length == 0 ? relative : mount + "/" + relative;
        }

        void Report(string path) => changes.Writer.TryWrite(path);

        void Remember(string fullPath)
        {
            if (StampOf(fullPath) is { } stamp)
            {
                stamps[fullPath] = stamp;
            }
        }
    }

    private static ConcurrentDictionary<string, FileStamp> Snapshot(string root, bool skipReparsePoints)
    {
        var stamps = new ConcurrentDictionary<string, FileStamp>(StringComparer.OrdinalIgnoreCase);
        var pending = new Stack<DirectoryInfo>();
        pending.Push(new DirectoryInfo(root));
        while (pending.TryPop(out DirectoryInfo? directory))
        {
            try
            {
                foreach (FileSystemInfo entry in directory.EnumerateFileSystemInfos())
                {
                    if (entry.Name.StartsWith('.') || (skipReparsePoints && (entry.Attributes & FileAttributes.ReparsePoint) != 0))
                    {
                        continue;
                    }

                    if (entry is DirectoryInfo child)
                    {
                        pending.Push(child);
                    }
                    else if (entry is FileInfo file)
                    {
                        stamps[file.FullName] = new FileStamp(file.LastWriteTimeUtc, file.Length);
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // An unreadable folder starts unstamped, so its first Changed event is still reported.
            }
        }

        return stamps;
    }

    private static FileStamp? StampOf(string fullPath)
    {
        try
        {
            var file = new FileInfo(fullPath);
            return file.Exists ? new FileStamp(file.LastWriteTimeUtc, file.Length) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private readonly record struct FileStamp(DateTime WriteUtc, long Length);
}
