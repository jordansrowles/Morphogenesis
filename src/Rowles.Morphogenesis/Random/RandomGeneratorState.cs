namespace Rowles.Morphogenesis.Random;

/// <summary>The four state words of a xoshiro256** generator.</summary>
/// <param name="State0">The first word.</param>
/// <param name="State1">The second word.</param>
/// <param name="State2">The third word.</param>
/// <param name="State3">The fourth word.</param>
public readonly record struct RandomGeneratorState(ulong State0, ulong State1, ulong State2, ulong State3);
