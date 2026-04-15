using System.Threading;

namespace BuffLibrary.Core;

/// <summary>
/// Thread-safe generator for unique buff IDs.
/// </summary>
public class IdGenerator
{
    private int _nextId = 1;
    public int Next() =>
        Interlocked.Increment(ref _nextId) - 1;
}
