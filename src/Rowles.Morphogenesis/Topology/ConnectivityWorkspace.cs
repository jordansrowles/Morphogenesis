namespace Rowles.Morphogenesis.Topology;

/// <summary>Reusable memory for connectivity checks. Do not share one between threads.</summary>
public sealed class ConnectivityWorkspace
{
    internal readonly int[] Queue;
    internal readonly int[] VisitedAt;
    internal int Generation;

    /// <summary>Creates a workspace.</summary>
    /// <param name="siteCount">The number of sites of the largest lattice it will be used with.</param>
    public ConnectivityWorkspace(int siteCount)
    {
        if (siteCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(siteCount));
        }

        Queue = new int[siteCount];
        VisitedAt = new int[siteCount];
    }
}
