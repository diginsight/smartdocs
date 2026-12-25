namespace Diginsight.SmartDocs.Web.Caching;

// Parallel sibling reads contribute to one transient build, not a permanent dependency index.
internal sealed class LevelInputDeadline : IDisposable
{
    private static readonly AsyncLocal<LevelInputDeadline?> Current = new();
    private readonly LevelInputDeadline? parent = Current.Value;
    private long earliest = long.MaxValue;

    public LevelInputDeadline() => Current.Value = this;
    public long UtcTicks => Interlocked.Read(ref earliest);
    public void Dispose() => Current.Value = parent;

    public static void Observe(long observedUtcTicks, TimeSpan tolerance)
    {
        if (Current.Value is not { } scope) return;
        long deadline = tolerance.Ticks >= long.MaxValue - observedUtcTicks
            ? long.MaxValue : observedUtcTicks + tolerance.Ticks;
        long old;
        do
        {
            old = Interlocked.Read(ref scope.earliest);
            if (old <= deadline) return;
        } while (Interlocked.CompareExchange(ref scope.earliest, deadline, old) != old);
    }
}
