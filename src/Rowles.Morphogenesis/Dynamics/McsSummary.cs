namespace Rowles.Morphogenesis.Dynamics;

/// <summary>Counts of what happened to a group of copy attempts, usually one Monte Carlo step.</summary>
/// <param name="Attempts">All attempts, including the ones an event kernel skipped.</param>
/// <param name="Accepted">Attempts that changed the lattice.</param>
/// <param name="Rejected">Attempts that were not allowed or not accepted.</param>
/// <param name="NoOps">Attempts between two sites of the same cell or of the medium.</param>
/// <param name="ConnectivityFallbacks">Attempts that needed a full search to check that a cell stays in one piece.</param>
public readonly record struct McsSummary(
    int Attempts,
    int Accepted,
    int Rejected,
    int NoOps,
    int ConnectivityFallbacks);
