using System.Linq;
using Content.Shared._Mono.Detection;
using Content.Shared.Atmos.Components;
using Content.Shared.Pinpointer;
using Robust.Shared.GameObjects;
using Robust.Shared.GameStates;
using Robust.Shared.Maths;
using Robust.Shared.Timing;

namespace Content.IntegrationTests.Tests._Mono;

public sealed class GridReplicationTest
{
    [Test]
    public async Task RegionQueue()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        await pair.Client.WaitAssertion(() =>
        {
            var em = pair.Client.EntMan;
            var nav = pair.Client.System<Content.Client.Pinpointer.NavMapSystem>();
            var source = em.Spawn();
            var first = em.Spawn();
            var second = em.Spawn();
            var data = em.AddComponent<NavMapComponent>(source);
            var a = em.AddComponent<NavMapComponent>(first);
            var b = em.AddComponent<NavMapComponent>(second);
            var owner = em.GetNetEntity(first);
            var other = em.GetNetEntity(second);
            const AtmosAlertsComputerUiKey key = AtmosAlertsComputerUiKey.Key;
            data.Chunks[default] = new(default);
            data.Chunks[default].TileData[0] = SharedNavMapSystem.FloorMask;
            data.RegionProperties[owner] = new(owner, key, [new(0, 0)]);
            data.RegionProperties[other] = new(other, key, [new(0, 0)]);

            void Apply(EntityUid uid, NavMapComponent component)
            {
                var state = em.GetComponentState(em.EventBus, data, null, default);
                var ev = new ComponentHandleState(state, null);
                em.EventBus.RaiseComponentEvent(uid, component, ref ev);
            }

            Apply(first, a);
            Apply(first, a);
            Apply(second, b);
            Assert.That(a.QueuedRegionsToFlood, Has.Count.EqualTo(2));
            nav.FrameUpdate(0f);
            Assert.That(a.RegionOverlays[owner].GridCoords, Has.Count.EqualTo(1));
            Assert.That(b.RegionOverlays, Is.Empty);
            data.RegionProperties.Remove(owner);
            Apply(second, b);
            nav.FrameUpdate(0f);
            Assert.That(b.RegionOverlays.Keys, Is.EquivalentTo(new[] { other }));
            Assert.That(a.RegionOverlays, Has.Count.EqualTo(1));
            nav.FrameUpdate(0f);
            Assert.That(a.RegionOverlays, Has.Count.EqualTo(2));
            Apply(second, b);
            Assert.That(b.QueuedRegionsToFlood, Is.Empty);
            data.Chunks[default].TileData[0] = 0;
            Apply(second, b);
            nav.FrameUpdate(0f);
            Assert.That(b.RegionOverlays[other].GridCoords, Is.Empty);
            data.RegionProperties[other] = data.RegionProperties[other] with { Color = Color.Red };
            Apply(first, a);
            Apply(second, b);
            em.DeleteEntity(first);
            nav.FrameUpdate(0f);
            Assert.That(b.RegionOverlays[other].Color, Is.EqualTo(Color.Red));
            em.DeleteEntity(second);
            em.DeleteEntity(source);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task RegionChangesAndServerHeat()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var map = await pair.CreateTestMap();
        var grid = map.Grid.Owner;
        var server = pair.Server;
        var em = server.EntMan;
        var nav = server.System<SharedNavMapSystem>();
        const AtmosAlertsComputerUiKey key = AtmosAlertsComputerUiKey.Key;
        var owner = em.GetNetEntity(grid);
        NavMapComponent component = null!;
        GameTick last = default;
        await server.WaitAssertion(() =>
        {
            var heat = em.GetComponent<ThermalSignatureComponent>(grid);
            Assert.That(heat.NetSyncEnabled, Is.False);
            heat.StoredHeat = 128f;
            component = em.EnsureComponent<NavMapComponent>(grid);
            nav.AddOrUpdateNavMapRegion(grid, component, owner, new(owner, key, [new(0, 1), new(2, 3)]));
            last = component.LastModifiedTick;
        });
        await pair.RunSeconds(1.25f);
        await pair.RunUntilSynced();
        var clientGrid = pair.ToClientUid(grid);
        await server.WaitAssertion(() =>
        {
            var heat = em.GetComponent<ThermalSignatureComponent>(grid);
            Assert.That(heat.TotalHeat, Is.Positive.And.LessThan(128f));
            nav.AddOrUpdateNavMapRegion(grid, component, owner, new(owner, key, [new(0, 1), new(2, 3)]));
            Assert.That(component.LastModifiedTick, Is.EqualTo(last));
            nav.AddOrUpdateNavMapRegion(grid, component, owner, new(owner, key, [new(2, 3), new(0, 1)]));
            Assert.That(component.LastModifiedTick, Is.GreaterThan(last));
            last = component.LastModifiedTick;
        });
        await pair.RunUntilSynced();
        await pair.Client.WaitAssertion(() =>
        {
            var client = pair.Client.EntMan;
            Assert.That(client.HasComponent<ThermalSignatureComponent>(clientGrid), Is.False);
            var region = client.GetComponent<NavMapComponent>(clientGrid).RegionProperties[owner];
            Assert.That(region.Seeds.First().X, Is.EqualTo(2));
        });
        await server.WaitAssertion(() =>
        {
            nav.AddOrUpdateNavMapRegion(grid, component, owner, new(owner, key, [new(2, 8), new(0, 1)]));
            Assert.That(component.LastModifiedTick, Is.GreaterThan(last));
            last = component.LastModifiedTick;
        });
        await pair.RunUntilSynced();
        await server.WaitAssertion(() =>
        {
            nav.AddOrUpdateNavMapRegion(grid, component, owner, new(owner, key, [new(2, 8), new(0, 1)]) { MaxArea = 400 });
            Assert.That(component.LastModifiedTick, Is.GreaterThan(last));
        });
        await pair.RunUntilSynced();
        await pair.Client.WaitAssertion(() =>
        {
            var region = pair.Client.EntMan.GetComponent<NavMapComponent>(clientGrid).RegionProperties[owner];
            Assert.That(region.MaxArea, Is.EqualTo(400));
            Assert.That(region.Seeds.Contains(new(2, 8)), Is.True);
        });
        await server.WaitAssertion(() => nav.RemoveNavMapRegion(grid, component, owner));
        await pair.RunUntilSynced();
        await pair.Client.WaitAssertion(() =>
            Assert.That(pair.Client.EntMan.GetComponent<NavMapComponent>(clientGrid).RegionProperties.ContainsKey(owner), Is.False));
        await pair.CleanReturnAsync();
    }
}
