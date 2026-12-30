namespace Rowles.Morphogenesis.Topology;

/// <summary>Whether a cell stays in one piece when it loses a site.</summary>
/// <param name="RemainsConnected">Whether the cell stays in one piece. It is false when no sites remain.</param>
/// <param name="UsedGlobalFallback">Whether the whole cell had to be searched.</param>
/// <param name="RemainingSites">The area of the cell after the loss.</param>
public readonly record struct ConnectivityEvaluation(bool RemainsConnected, bool UsedGlobalFallback, int RemainingSites);
