using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;
using GTFO_GUIEditor.Services;
using Xunit;

namespace GTFO_GUIEditor.Tests;

public class PersistentIdAllocatorTests
{
    [Fact]
    public void Allocate_SkipsRegisteredIds()
    {
        var allocator = new PersistentIdAllocator(10);
        allocator.RegisterExisting(new uint[] { 10, 11, 13 });

        Assert.Equal(12u, allocator.Allocate());
        Assert.Equal(14u, allocator.Allocate());
    }

    [Fact]
    public void Allocate_RequestedRegisteredId_IsHonouredToOverrideVanillaBlocks()
    {
        var allocator = new PersistentIdAllocator();
        allocator.RegisterExisting(5);

        Assert.Equal(5u, allocator.Allocate(5));
    }

    [Fact]
    public void Allocate_SameRequestedIdTwice_ReturnsFreshIdInsteadOfDuplicate()
    {
        var allocator = new PersistentIdAllocator();

        uint first = allocator.Allocate(7);
        uint second = allocator.Allocate(7);

        Assert.Equal(7u, first);
        Assert.NotEqual(first, second);
        Assert.Equal(PersistentIdAllocator.DefaultStartingId, second);
    }

    [Fact]
    public void Allocate_NeverHandsOutAnIdThatWasExplicitlyRequestedEarlier()
    {
        var allocator = new PersistentIdAllocator(100);

        allocator.Allocate(100);

        Assert.Equal(101u, allocator.Allocate());
    }

    [Fact]
    public void Allocate_IsThreadSafe()
    {
        var allocator = new PersistentIdAllocator();
        var ids = new ConcurrentBag<uint>();

        Parallel.For(0, 2000, _ => ids.Add(allocator.Allocate()));

        Assert.Equal(2000, ids.Distinct().Count());
    }
}
