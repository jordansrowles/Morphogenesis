using Rowles.Morphogenesis.Energy;

namespace Rowles.Morphogenesis.Dynamics;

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
