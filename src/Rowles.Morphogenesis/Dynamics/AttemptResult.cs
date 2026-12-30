using Rowles.Morphogenesis.Energy;

namespace Rowles.Morphogenesis.Dynamics;

/// <summary>The outcome of one copy attempt.</summary>
/// <param name="TargetIndex">The site that would change.</param>
/// <param name="SourceIndex">The site that would be copied, or -1 when it is outside a lattice with walls.</param>
/// <param name="OldCellId">The cell ID at the target before the attempt.</param>
/// <param name="NewCellId">The cell ID at the source, or 0 when it is outside a lattice with walls.</param>
/// <param name="Status">Whether the copy was made.</param>
/// <param name="RejectionReason">Why the copy was rejected.</param>
/// <param name="DeltaH">The energy change. It is zero when the energy was not calculated.</param>
/// <param name="AcceptanceProbability">The probability of accepting the copy, or null when it was not calculated.</param>
/// <param name="AcceptanceRandomValue">The random value compared with the probability, or null when none was drawn.</param>
/// <param name="UsedGlobalConnectivityFallback">Whether the nearby sites were not enough to tell if the cell stays in one piece.</param>
public readonly record struct AttemptResult(
    int TargetIndex,
    int SourceIndex,
    int OldCellId,
    int NewCellId,
    AttemptStatus Status,
    RejectionReason RejectionReason,
    HamiltonianBreakdown DeltaH,
    double? AcceptanceProbability,
    double? AcceptanceRandomValue,
    bool UsedGlobalConnectivityFallback);
