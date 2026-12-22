using System.Numerics;
using Robust.Shared.Serialization;

namespace Content.Shared._Mono.Sandbox;

[Serializable, NetSerializable]
public enum SandboxUiKey : byte { Key }

[Serializable, NetSerializable]
public enum SandboxVisuals : byte { Running }

[Serializable, NetSerializable]
public enum SandboxMode : byte { Active, SemiActive, Passive, Cursor }

[Serializable, NetSerializable]
public enum SandboxOrder : byte { Launch, Retask, Hold, Resume, Attack, Destroy }

[Serializable, NetSerializable]
public enum SandboxPhase : byte { Cruise, Route, Orbit, Terminal, Hold, Inertial }

[Serializable, NetSerializable]
public enum SandboxRound : byte { Empty, Legacy, BVK, BVCM, Atlant }

[Serializable, NetSerializable]
public sealed record SandboxPlan(SandboxMode Mode, Vector2 Aim, Vector2[] Route, NetEntity[] Tracks,
    bool Loiter, bool Link, bool Weave, string? Company, bool ExcludeCompany)
{
    public const int MaxPoints = 12;
    public const int MaxTracks = 16;
    public const int MaxSalvo = 16;
}

[Serializable, NetSerializable]
public record struct SandboxTube(NetEntity Id, SandboxRound Round, SandboxRound Other, int Cooldown)
{
    public bool CanLaunch(SandboxRound round) => Cooldown == 0 &&
        round is SandboxRound.BVK or SandboxRound.BVCM or SandboxRound.Atlant && (Round == round || Other == round);
}

[Serializable, NetSerializable]
public record struct SandboxTrack(NetEntity Id, Vector2 Position, string? Name, bool Locked);

[Serializable, NetSerializable]
public record struct SandboxContact(NetEntity Id, int Flight, SandboxRound Round, SandboxMode Mode,
    SandboxPhase Phase, Vector2 Position, NetEntity? Target, int Remaining, int Decoys, int Load, bool Offline);

[Serializable, NetSerializable]
public sealed class SandboxState(int revision, Vector2 origin, float range, bool online, SandboxTube[] tubes,
    SandboxTrack[] tracks, SandboxContact[] missiles, SandboxCosts costs, int capacity, int load) : BoundUserInterfaceMessage
{
    public SandboxCosts Costs = costs;
    public int Capacity = capacity;
    public int Load = load;
    public int Revision = revision;
    public Vector2 Origin = origin;
    public float Range = range;
    public bool Online = online;
    public SandboxTube[] Tubes = tubes;
    public SandboxTrack[] Tracks = tracks;
    public SandboxContact[] Missiles = missiles;
}

[Serializable, NetSerializable]
public sealed class SandboxCommand(int revision, SandboxOrder order, NetEntity[] selection, SandboxPlan? plan,
    SandboxRound[] rounds) : BoundUserInterfaceMessage
{
    public int Revision = revision;
    public SandboxOrder Order = order;
    public NetEntity[] Selection = selection;
    public SandboxPlan? Plan = plan;
    public SandboxRound[] Rounds = rounds;
}

[Serializable, NetSerializable]
public sealed class SandboxAim(int flight, Vector2 point) : BoundUserInterfaceMessage
{
    public int Flight = flight;
    public Vector2 Point = point;
}
