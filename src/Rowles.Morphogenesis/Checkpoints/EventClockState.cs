namespace Rowles.Morphogenesis.Checkpoints;

/// <summary>
/// The part of an event kernel that the lattice does not determine. The order of both proposal sets matters because
/// the kernel selects members by position.
/// </summary>
public sealed record EventClockState(
    bool Waiting,
    long SkipsRemaining,
    int[] BorderSites,
    int[] DirectedProposals,
    long EventProposals,
    long AcceptedCopies,
    long NoOpProposals,
    long HardConstraintRejections,
    long EnergyRejections,
    long FixedWallRejections);
