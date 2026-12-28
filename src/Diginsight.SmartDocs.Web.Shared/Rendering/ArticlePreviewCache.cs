using Diginsight.SmartDocs.Web.Shared.Services;

namespace Diginsight.SmartDocs.Web.Shared.Rendering;

/// <summary>
/// The articles this tab has recently confirmed with the server, kept so a revisit can show at once
/// while its update check runs. Bounded by entries and by estimated size, least recently used first.
/// Only a page confirmed by a <c>200</c> with a strong entity tag is admitted: a later check can then
/// prove it unchanged. Nothing here is persisted, so a full reload starts empty.
/// </summary>
public sealed class ArticlePreviewCache
{
    public const int DefaultMaxEntries = 32;
    public const long DefaultMaxBytes = 8L * 1024 * 1024;

    private readonly object _gate = new();
    private readonly Dictionary<string, LinkedListNode<Entry>> _entries = new(StringComparer.Ordinal);
    private readonly LinkedList<Entry> _recency = new();
    private long _bytes;

    public ArticlePreviewCache() : this(DefaultMaxEntries, DefaultMaxBytes)
    {
    }

    public ArticlePreviewCache(int maxEntries, long maxBytes)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxEntries);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxBytes);
        MaxEntries = maxEntries;
        MaxBytes = maxBytes;
    }

    public int MaxEntries { get; }

    public long MaxBytes { get; }

    /// <summary>Raised, outside the lock, with the keys of entries removed by an invalidation.</summary>
    public event Action<IReadOnlyCollection<string>>? Invalidated;

    /// <summary>Also raised for the initial, oversize or preview-disabled article, which has no entry.</summary>
    public event Action<string>? SourceChanged;

    public void NotifySourceChanged(string path)
    {
        lock (_gate)
        {
            foreach (string route in _entries.Keys.ToArray())
            {
                if (PageLoader.Candidates(route).Contains(path, StringComparer.OrdinalIgnoreCase))
                    RemoveLocked(route);
            }
        }

        // The view replaces any pending check, so don't also wake it via Invalidated.
        SourceChanged?.Invoke(path);
    }

    public int Count
    {
        get { lock (_gate) return _entries.Count; }
    }

    public long Bytes
    {
        get { lock (_gate) return _bytes; }
    }

    /// <summary>The cache key for a route: its path with the mount segment, without a fragment.</summary>
    public static string Key(string? route)
    {
        string path = route ?? string.Empty;
        int cut = path.IndexOfAny(['#', '?']);
        if (cut >= 0)
        {
            path = path[..cut];
        }

        return path.Replace('\\', '/').Trim('/').ToLowerInvariant();
    }

    /// <summary>A strong entity tag is quoted and not marked weak (<c>W/</c>).</summary>
    public static bool IsStrong(string? etag) =>
        etag is { Length: >= 2 } && etag[0] == '"' && etag[^1] == '"';

    /// <summary>Two bytes per character of HTML, title, and heading text and identifiers.</summary>
    public static long EstimateBytes(RenderedPage page)
    {
        long chars = (long)page.Html.Length + page.Title.Length;
        foreach (TocEntry entry in page.Toc)
        {
            chars += entry.Text.Length + entry.Id.Length;
        }

        return chars * 2;
    }

    public bool TryGet(string? route, out RenderedPage page, out string etag)
    {
        lock (_gate)
        {
            if (_entries.TryGetValue(Key(route), out LinkedListNode<Entry>? node))
            {
                _recency.Remove(node);
                _recency.AddFirst(node);
                page = node.Value.Page;
                etag = node.Value.ETag;
                return true;
            }
        }

        page = null!;
        etag = null!;
        return false;
    }

    /// <summary>
    /// Saves a confirmed page, replacing any earlier copy. A page that may not be saved — no strong
    /// entity tag, or larger than the whole budget — removes the earlier copy instead, so a stale one
    /// never outlives the answer that superseded it.
    /// </summary>
    /// <returns>True when the page was saved.</returns>
    public bool Admit(string? route, RenderedPage page, string? etag)
    {
        ArgumentNullException.ThrowIfNull(page);
        string key = Key(route);
        long size = EstimateBytes(page);
        lock (_gate)
        {
            RemoveLocked(key);
            if (!IsStrong(etag) || size > MaxBytes)
            {
                return false;
            }

            var node = new LinkedListNode<Entry>(new Entry(key, page, etag!, size));
            _recency.AddFirst(node);
            _entries[key] = node;
            _bytes += size;
            while (_entries.Count > MaxEntries || _bytes > MaxBytes)
            {
                RemoveLocked(_recency.Last!.Value.Key);
            }

            return true;
        }
    }

    public bool Remove(string? route)
    {
        lock (_gate)
        {
            return RemoveLocked(Key(route));
        }
    }

    /// <summary>
    /// Removes the entries at or under each folder prefix and raises <see cref="Invalidated"/> with the
    /// removed keys. An empty prefix matches nothing: clearing everything is <see cref="Clear"/>.
    /// </summary>
    public IReadOnlyCollection<string> RemoveUnder(IEnumerable<string> prefixes)
    {
        string[] folders = prefixes.Select(p => Key(p)).Where(p => p.Length > 0).Distinct().ToArray();
        var removed = new List<string>();
        if (folders.Length > 0)
        {
            lock (_gate)
            {
                foreach (string key in _entries.Keys.ToArray())
                {
                    if (folders.Any(f => key == f || key.StartsWith(f + "/", StringComparison.Ordinal)))
                    {
                        RemoveLocked(key);
                        removed.Add(key);
                    }
                }
            }
        }

        if (removed.Count > 0)
        {
            Invalidated?.Invoke(removed);
        }

        return removed;
    }

    /// <summary>
    /// Removes the saved copies under the folders a metadata change reports. The change carries the
    /// changed folders together with all their ancestors, so only the deepest are used: removing
    /// under an ancestor would discard every article in the space. A missed copy is still safe,
    /// because its delayed check compares entity tags with the server.
    /// </summary>
    public IReadOnlyCollection<string> RemoveChanged(IEnumerable<string> reportedFolders) =>
        RemoveUnder(DeepestFolders(reportedFolders));

    /// <summary>The non-empty folders that are not an ancestor of another reported folder.</summary>
    public static IReadOnlyList<string> DeepestFolders(IEnumerable<string> folders)
    {
        string[] keys = folders.Select(f => Key(f)).Where(f => f.Length > 0).Distinct().ToArray();
        return keys
            .Where(f => !keys.Any(other => other.StartsWith(f + "/", StringComparison.Ordinal)))
            .ToArray();
    }

    public void Clear()
    {
        string[] removed;
        lock (_gate)
        {
            removed = _entries.Keys.ToArray();
            _entries.Clear();
            _recency.Clear();
            _bytes = 0;
        }

        if (removed.Length > 0)
        {
            Invalidated?.Invoke(removed);
        }
    }

    private bool RemoveLocked(string key)
    {
        if (!_entries.Remove(key, out LinkedListNode<Entry>? node))
        {
            return false;
        }

        _recency.Remove(node);
        _bytes -= node.Value.Size;
        return true;
    }

    private sealed record Entry(string Key, RenderedPage Page, string ETag, long Size);
}
