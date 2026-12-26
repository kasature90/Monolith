using Content.Shared.Hands.Components;
using Content.Shared.Weapons.Ranged.Components;
using Robust.Shared.Map;

namespace Content.Shared.Weapons.Ranged.Systems;

public abstract partial class SharedGunSystem
{
    public EntityCoordinates GetAimOffset(EntityUid user, Entity<GunComponent> gun, MapCoordinates cursor)
    {
        var xform = Transform(user);
        if (gun.Comp.SelectedMode == SelectiveFire.Burst || gun.Comp.BurstActivated ||
            (xform.ParentUid != xform.GridUid && xform.ParentUid != xform.MapUid) ||
            !TryComp<HandsComponent>(user, out var hands) || hands.ActiveHandEntity != gun.Owner)
            return TransformSystem.ToCoordinates(user, cursor);

        var point = TransformSystem.ToCoordinates(xform.ParentUid, cursor);
        return point.Offset(-xform.LocalPosition);
    }

    private bool TryResolveAim(EntityUid user, EntityCoordinates offset, out EntityCoordinates aim)
    {
        aim = offset;
        if (!offset.IsValid(EntityManager) || !float.IsFinite(offset.Position.LengthSquared()))
            return false;

        if (offset.EntityId == user)
            return true;

        var xform = Transform(user);
        var rotation = -xform.LocalRotation;
        if (offset.EntityId != xform.ParentUid)
        {
            var basis = Transform(offset.EntityId);
            if (basis.MapID != xform.MapID || (basis.GridUid != offset.EntityId && basis.MapUid != offset.EntityId))
                return false;

            rotation = TransformSystem.GetWorldRotation(basis) - TransformSystem.GetWorldRotation(xform);
        }

        aim = new EntityCoordinates(user, rotation.RotateVec(offset.Position));
        return true;
    }
}
