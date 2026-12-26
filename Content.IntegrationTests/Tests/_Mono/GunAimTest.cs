using System.Numerics;
using Content.IntegrationTests.Tests.Movement;
using Content.Shared.CombatMode;
using Content.Shared.Damage;
using Content.Shared.Hands.Components;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Events;
using Content.Shared.Weapons.Ranged.Systems;
using Content.Shared.Wieldable;
using Content.Shared.Wieldable.Components;
using Robust.Shared;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._Mono;

public sealed class GunAimTest : MovementTest
{
    [TestCase(0, true, false)]
    [TestCase(90, true, false)]
    [TestCase(90, false, false)]
    [TestCase(90, true, true)]
    public async Task TurnBeforeShot(int gridTurn, bool aimAtTarget, bool leaveGrid)
    {
        await Server.WaitPost(() =>
        {
            Server.CfgMan.SetCVar(CVars.NetTickrate, 60);
            var side = Hands.ActiveHand!.Location == HandLocation.Left ? HandLocation.Right : HandLocation.Left;
            HandSys.AddHand(SPlayer, "offhand", side, Hands);
        });
        await RunTicks(16);
        var rifle = await PlaceInHands("WeaponRifleAnnie");
        var gun = ToServer(rifle);
        await Server.WaitPost(() =>
        {
            Server.System<SharedCombatModeSystem>().SetInCombatMode(SPlayer, true);
            var magazine = SEntMan.GetComponent<ChamberMagazineAmmoProviderComponent>(gun);
            Server.System<SharedGunSystem>().SetBoltClosed(gun, magazine, true, SPlayer);
        });
        await RunTicks(65);
        await Server.WaitAssertion(() =>
        {
            var wieldable = SEntMan.GetComponent<WieldableComponent>(gun);
            Assert.That(Server.System<SharedWieldableSystem>().TryWield(gun, wieldable, SPlayer), Is.True);
        });
        await RunTicks(65);
        Assert.That(CTiming.TickRate, Is.EqualTo(60));

        var offset = new Vector2(0.75f, 0);
        var aim = NetCoordinates.Invalid;
        await Client.WaitAssertion(() =>
        {
            var guns = Client.System<SharedGunSystem>();
            Assert.That(guns.TryGetGun(CPlayer, out var held), Is.True);
            Assert.That(held.Comp.SelectedMode, Is.EqualTo(SelectiveFire.FullAuto));
            var cursor = Client.System<SharedTransformSystem>().GetMapCoordinates(CPlayer).Offset(aimAtTarget ? offset : -offset);
            aim = CEntMan.GetNetCoordinates(guns.GetAimOffset(CPlayer, held, cursor));
        });

        var target = EntityUid.Invalid;
        var before = new GetAmmoCountEvent();
        await Server.WaitAssertion(() =>
        {
            var xform = SEntMan.GetComponent<TransformComponent>(SPlayer);
            Assert.That(xform.ParentUid, Is.EqualTo(MapData.Grid.Owner));
            var rotation = Angle.FromDegrees(gridTurn);
            Transform.SetWorldRotation(MapData.Grid.Owner, rotation);
            Transform.SetLocalRotation(SPlayer, xform.LocalRotation + Angle.FromDegrees(180));
            if (leaveGrid)
                Transform.SetCoordinates(SPlayer, new EntityCoordinates(MapData.MapUid, 20f, 20f));
            else
                Transform.SetLocalPosition(SPlayer, xform.LocalPosition + Vector2.UnitX);

            target = SEntMan.SpawnAttachedTo("MobHuman", xform.Coordinates.Offset(leaveGrid ? rotation.RotateVec(offset) : offset));
            SEntMan.EventBus.RaiseLocalEvent(gun, ref before);
        });
        var request = new RequestShootEvent { Gun = rifle, Coordinates = aim, Target = SEntMan.GetNetEntity(target) };
        await Client.WaitPost(() => CEntMan.RaisePredictiveEvent(request));
        await RunTicks(20);

        await Server.WaitAssertion(() =>
        {
            var after = new GetAmmoCountEvent();
            SEntMan.EventBus.RaiseLocalEvent(gun, ref after);
            Assert.That(after.Count, Is.EqualTo(before.Count - 1));
            Assert.That(SEntMan.GetComponent<DamageableComponent>(target).Damage["Piercing"] > 0, Is.EqualTo(aimAtTarget));
            Assert.That(SEntMan.GetComponent<DamageableComponent>(SPlayer).Damage["Piercing"].Float(), Is.Zero);
        });
    }
}
