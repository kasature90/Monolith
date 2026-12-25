using System.Collections.Generic;
using Content.Client.Pinpointer;
using NUnit.Framework;
using Robust.Shared.Maths;

namespace Content.Tests._Mono;

[TestFixture]
public sealed class NavMapRegionTest
{
    [Test]
    public void SeparatedRoomsStaySeparate()
    {
        var tiles = new HashSet<Vector2i>();
        foreach (var offset in new[] { -500, 500 })
        {
            for (var x = 0; x < 12; x++)
            for (var y = 0; y < 25; y++)
                tiles.Add(new Vector2i(x + offset, y + offset));
        }

        Assert.That(NavMapSystem.GetMergedRegionTiles(tiles), Has.Count.EqualTo(2));
        CheckCoverage(tiles);
    }

    [Test]
    public void HolesAndDisconnectedRows()
    {
        var tiles = new HashSet<Vector2i>();
        CheckCoverage(tiles);
        for (var y = -12; y <= 12; y++)
        for (var x = -12; x <= 12; x++)
        {
            if (y != 0 && (x % 3 != 0 || y % 3 != 0))
                tiles.Add(new Vector2i(x, y));
        }

        CheckCoverage(tiles);
    }

    private static void CheckCoverage(HashSet<Vector2i> tiles)
    {
        var covered = new HashSet<Vector2i>();
        foreach (var (start, end) in NavMapSystem.GetMergedRegionTiles(tiles))
        {
            for (var y = start.Y; y <= end.Y; y++)
            for (var x = start.X; x <= end.X; x++)
                Assert.That(covered.Add(new Vector2i(x, y)), Is.True);
        }

        Assert.That(covered, Is.EquivalentTo(tiles));
    }
}
