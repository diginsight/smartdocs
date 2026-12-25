using System.Collections.Concurrent;

namespace Diginsight.SmartDocs.Web.Navigation;

/// <summary>A requested watcher is not evidence of live coverage until its root exists and monitoring starts.</summary>
public sealed class FileSystemWatchState
{
    private readonly ConcurrentDictionary<string, byte> watching = new(StringComparer.OrdinalIgnoreCase);
    internal void Start(string id) => watching[id] = 0;
    internal void Stop(string id) => watching.TryRemove(id, out _);
    public bool Covers(string id) => watching.ContainsKey(id);
}
