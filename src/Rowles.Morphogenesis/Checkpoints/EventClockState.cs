namespace Rowles.Morphogenesis.Checkpoints;

/// <summary>
/// The part of an event kernel that the lattice does not determine. The order of both proposal sets matters because
/// the kernel selects members by position.
/// </summary>
/// <param name="Waiting">Whether the wait for the next evaluated attempt has been drawn.</param>
/// <param name="SkipsRemaining">Attempts left to skip before the next evaluated one.</param>
/// <param name="BorderSites">The border sites in selection order.</param>
/// <param name="DirectedProposals">The unlike site pairs in selection order.</param>
/// <param name="EventProposals">Attempts that were evaluated.</param>
/// <param name="AcceptedCopies">Attempts that changed the lattice.</param>
/// <param name="NoOpProposals">Attempts that could not change anything, skipped or not.</param>
/// <param name="HardConstraintRejections">Attempts that would have removed or split a cell.</param>
/// <param name="EnergyRejections">Attempts that raised the energy and were not accepted.</param>
/// <param name="FixedWallRejections">Attempts to copy from outside a lattice with walls.</param>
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
