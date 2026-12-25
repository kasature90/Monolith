using System.Linq;
using Content.Shared.Pinpointer;
using Robust.Shared.GameStates;

namespace Content.Client.Pinpointer;

public sealed partial class NavMapSystem : SharedNavMapSystem
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<NavMapComponent, ComponentHandleState>(OnHandleState);
    }

    // Mono
    private void OnHandleState(EntityUid uid, NavMapComponent component, ref ComponentHandleState args)
    {
        Dictionary<Vector2i, int[]> modifiedChunks;
        Dictionary<NetEntity, NavMapBeacon> beacons;
        Dictionary<NetEntity, NavMapRegionProperties> regions;

        switch (args.Current)
        {
            case NavMapDeltaState delta:
            {
                modifiedChunks = delta.ModifiedChunks;
                beacons = delta.Beacons;
                regions = delta.Regions;

                foreach (var index in component.Chunks.Keys)
                {
                    if (!delta.AllChunks!.Contains(index))
                    {
                        component.Chunks.Remove(index);
                        QueueAffectedRegions(index);
                    }
                }

                break;
            }
            case NavMapState state:
            {
                modifiedChunks = state.Chunks;
                beacons = state.Beacons;
                regions = state.Regions;

                foreach (var index in component.Chunks.Keys)
                {
                    if (!state.Chunks.ContainsKey(index))
                    {
                        component.Chunks.Remove(index);
                        QueueAffectedRegions(index);
                    }
                }

                break;
            }
            default:
                return;
        }

        // Mono Start
        // Remove stale region owners
        foreach (var owner in component.RegionProperties.Keys)
        {
            if (!regions.TryGetValue(owner, out var region) || region.Seeds.Count == 0)
                RemoveNavMapRegion(uid, component, owner);
        }
        // Mono End

        // Update region data and queue new regions for flooding
        foreach (var (regionOwner, regionData) in regions)
        {
            if (!regionData.Seeds.Any())
                continue;

            // Mono Start
            if (component.RegionProperties.TryGetValue(regionOwner, out var previous) &&
                SameRegion(previous, regionData) && component.RegionOverlays.ContainsKey(regionOwner))
                continue;

            component.RegionProperties[regionOwner] = regionData;
            QueueRegion(regionOwner);
            // Mono End
        }

        // Modify chunks
        foreach (var (origin, chunk) in modifiedChunks)
        {
            // Mono Start
            if (component.Chunks.TryGetValue(origin, out var old) && old.TileData.AsSpan().SequenceEqual(chunk))
                continue;
            // Mono End

            var newChunk = new NavMapChunk(origin);
            Array.Copy(chunk, newChunk.TileData, chunk.Length);
            component.Chunks[origin] = newChunk;

            // If the affected chunk intersects one or more regions, re-flood them
            QueueAffectedRegions(origin);
        }

        // Refresh beacons
        component.Beacons.Clear();
        foreach (var (nuid, beacon) in beacons)
        {
            component.Beacons[nuid] = beacon;
        }

        void QueueAffectedRegions(Vector2i origin)
        {
            if (!component.ChunkToRegionOwnerTable.TryGetValue(origin, out var affectedOwners))
                return;

            // Mono Start
            foreach (var affectedOwner in affectedOwners)
                QueueRegion(affectedOwner);
        }

        void QueueRegion(NetEntity owner)
        {
            if (!component.QueuedRegionOwners.Add(owner))
                return;

            if (component.QueuedRegionsToFlood.Count == 0)
                QueueGrid(uid);
            component.QueuedRegionsToFlood.Enqueue(owner);
        }
        // Mono End
    }
}
