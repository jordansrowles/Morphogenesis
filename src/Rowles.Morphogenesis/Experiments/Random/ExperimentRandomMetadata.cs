using Rowles.Morphogenesis.Random;

namespace Rowles.Morphogenesis.Experiments.Random;

/// <summary>Identifies the pseudorandom algorithm and deterministic seed policy used by an experiment.</summary>
/// <param name="Algorithm">The name of the random generator.</param>
/// <param name="SeedDerivationScheme">The version of the rule that derives seeds.</param>
public sealed record ExperimentRandomMetadata(string Algorithm, string SeedDerivationScheme)
{
    /// <summary>The algorithm and rule that this library uses.</summary>
    public static ExperimentRandomMetadata Current { get; } =
        new(Xoshiro256StarStar.AlgorithmName, ExperimentSeedDerivation.SchemeVersion);

    /// <summary>Checks that this library can reproduce the random numbers.</summary>
    /// <exception cref="NotSupportedException">The algorithm or rule is different.</exception>
    public void Validate()
    {
        if (Algorithm != Xoshiro256StarStar.AlgorithmName || SeedDerivationScheme != ExperimentSeedDerivation.SchemeVersion)
        {
            throw new NotSupportedException("The experiment result uses an unsupported PRNG or seed derivation scheme.");
        }
    }
}
