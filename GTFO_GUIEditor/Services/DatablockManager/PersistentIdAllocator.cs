using System;
using System.Collections.Generic;

namespace GTFO_GUIEditor.Services;

/// <summary>
/// Allocates and manages unique persistent IDs for datablocks and synthesized items.
/// </summary>
/// <remarks>
/// IDs registered via <see cref="RegisterExisting(uint)"/> (e.g. vanilla blocks) are skipped by automatic
/// allocation but may still be explicitly requested, which is how custom blocks override vanilla ones.
/// An ID can only be handed out once per allocator; a repeated request gets a fresh ID instead of a duplicate.
/// Instances are thread-safe.
/// </remarks>
public class PersistentIdAllocator
{
    /// <summary>First ID used for synthesized blocks; well above the vanilla ID range.</summary>
    public const uint DefaultStartingId = 100000;

    private readonly object _sync = new();
    private readonly HashSet<uint> _usedIds = new();
    private readonly HashSet<uint> _allocatedIds = new();
    private uint _nextOffset;

    public PersistentIdAllocator(uint startingOffset = DefaultStartingId)
    {
        _nextOffset = startingOffset;
    }

    public void RegisterExisting(uint id)
    {
        if (id == 0) return;

        lock (_sync)
        {
            _usedIds.Add(id);
        }
    }

    public void RegisterExisting(IEnumerable<uint> ids)
    {
        foreach (var id in ids)
        {
            RegisterExisting(id);
        }
    }

    public uint Allocate(uint? requestedId = null)
    {
        lock (_sync)
        {
            if (requestedId is > 0)
            {
                uint requested = requestedId.Value;
                if (_allocatedIds.Add(requested))
                {
                    _usedIds.Add(requested);
                    return requested;
                }

                AppLog.Warn($"Persistent ID {requested} was requested more than once; assigning a new ID to avoid a duplicate block.");
            }

            while (_nextOffset == 0 || _usedIds.Contains(_nextOffset))
            {
                _nextOffset = checked(_nextOffset + 1);
            }

            uint allocated = _nextOffset;
            _nextOffset = allocated == uint.MaxValue ? 0 : allocated + 1;
            _usedIds.Add(allocated);
            _allocatedIds.Add(allocated);
            return allocated;
        }
    }
}
