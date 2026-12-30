namespace Rowles.Morphogenesis.Topology;

public readonly record struct ConnectivityEvaluation(bool RemainsConnected, bool UsedGlobalFallback, int RemainingSites);
