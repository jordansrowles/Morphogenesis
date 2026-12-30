namespace Rowles.Morphogenesis.Dynamics;

public readonly record struct McsSummary(
    int Attempts,
    int Accepted,
    int Rejected,
    int NoOps,
    int ConnectivityFallbacks);
