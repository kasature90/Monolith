using System.Linq;
using System.Numerics;
using Content.Shared._CE.ZLevels.Core.Components;
using Content.Shared._CE.ZLevels.Core.EntitySystems;
using Content.Shared.CCVar;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._Mono.Movement;

public sealed class ZLevelActivationTest
{
    [Test]
    public async Task ResumeAfterMovement()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var map = await pair.CreateTestMap();
        await pair.RunUntilSynced();
        var grid = pair.ToClientUid(map.Grid.Owner);
        var client = pair.Client;
        await client.WaitAssertion(() =>
        {
            var z = client.System<CESharedZLevelsSystem>();
            var transforms = client.System<SharedTransformSystem>();
            var em = client.EntMan;
            var coords = new EntityCoordinates(grid, 0.5f, 0.5f);
            var first = em.SpawnAttachedTo(null, coords);
            var second = em.SpawnAttachedTo(null, coords);
            var a = em.EnsureComponent<CEZPhysicsComponent>(first);
            em.EnsureComponent<CEZPhysicsComponent>(second);
            z.Update(0f);
            z.SleepBody((first, a));
            client.CfgMan.SetCVar(CCVars.ZLevelsPhysicsClientSimulation, false);
            transforms.SetLocalPosition(first, new Vector2(0.4f, 0.5f));
            transforms.SetLocalPosition(first, new Vector2(0.6f, 0.5f));
            transforms.SetLocalPosition(second, new Vector2(0.4f, 0.5f));
            em.DeleteEntity(second);
            z.Update(0f);
            Assert.That(a.Sleeping, Is.True);
            client.CfgMan.SetCVar(CCVars.ZLevelsPhysicsClientSimulation, true);
            z.Update(0f);
            Assert.That(a.Sleeping, Is.False);
            z.SleepBody((first, a));
            transforms.SetLocalPosition(first, new Vector2(0.5f, 0.5f));
            z.Update(0f);
            Assert.That(a.Sleeping, Is.False);
            em.DeleteEntity(first);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task WakeAfterPruning()
    {
        await using var pair = await PoolManager.GetServerClient();
        var map = await pair.CreateTestMap();
        var server = pair.Server;
        await server.WaitAssertion(() =>
        {
            var em = server.EntMan;
            var z = server.System<CESharedZLevelsSystem>();
            var coords = new EntityCoordinates(map.Grid.Owner, 0.5f, 0.5f);
            var first = em.SpawnAttachedTo(null, coords);
            var second = em.SpawnAttachedTo(null, coords);
            var a = em.EnsureComponent<CEZPhysicsComponent>(first);
            var b = em.EnsureComponent<CEZPhysicsComponent>(second);
            z.WakeBody((first, a));
            z.WakeBody((second, b));
            z.WakeBody((first, a));
            Assert.That(z.ActiveBodies.Where(id => id == first || id == second), Is.EqualTo(new[] { first, second }));
            z.SleepBody((first, a));
            z.WakeBody((first, a));
            Assert.That(z.ActiveBodies.Where(id => id == first || id == second), Is.EqualTo(new[] { second, first }));
            z.Update(0f);
            Assert.That(z.ActiveBodies, Does.Not.Contain(first));
            z.WakeBody((first, a));
            Assert.That(z.ActiveBodies, Does.Contain(first));
            em.DeleteEntity(first);
            Assert.That(z.ActiveBodies, Does.Not.Contain(first));
            em.DeleteEntity(second);
        });
        await pair.CleanReturnAsync();
    }
}
