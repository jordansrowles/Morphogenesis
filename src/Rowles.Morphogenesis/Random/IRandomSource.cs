namespace Rowles.Morphogenesis.Random;

/// <summary>A source of random numbers for a simulation.</summary>
public interface IRandomSource
{
    /// <summary>Returns a uniform integer from 0 up to, but not including, the bound.</summary>
    /// <param name="exclusiveUpperBound">The bound, which must be positive.</param>
    int NextInt(int exclusiveUpperBound);

    /// <summary>Returns a uniform value from 0 up to, but not including, 1.</summary>
    double NextDouble();
}
