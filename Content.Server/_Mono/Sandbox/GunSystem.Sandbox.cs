using Content.Server._Mono.Sandbox;
using Content.Shared._Mono.Sandbox;
using Content.Shared.Weapons.Ranged.Components;
using Robust.Shared.Map;

namespace Content.Server.Weapons.Ranged.Systems;

public sealed partial class GunSystem
{
    internal SandboxRound SandboxLoad(EntityUid gun)
    {
        if (!TryComp<BallisticAmmoProviderComponent>(gun, out var ammo) || ammo.Entities.Count == 0)
            return SandboxRound.Empty;
        var round = ammo.Entities[ammo.FireInLoadOrder ? 0 : ammo.Entities.Count - 1];
        return TryComp<SandboxPayloadComponent>(round, out var payload) ? payload.Round : SandboxRound.Legacy;
    }

    internal bool ShootSandbox(EntityUid uid, GunComponent gun, EntityCoordinates point)
    {
        if (TryComp<AutoShootGunComponent>(uid, out var auto) && (auto.Enabled || auto.RemainingTime > TimeSpan.Zero))
            return false;
        if (auto != null)
            auto.RemainingTime = Timing.TickPeriod;
        try
        {
            AttemptShoot(uid, uid, gun, point);
            return true;
        }
        finally
        {
            gun.ShootCoordinates = null;
            if (auto != null)
                auto.RemainingTime = TimeSpan.Zero;
        }
    }
}
