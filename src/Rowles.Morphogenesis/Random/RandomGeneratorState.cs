namespace Rowles.Morphogenesis.Random;

/// <summary>The four state words of a xoshiro256** generator.</summary>
public readonly record struct RandomGeneratorState(ulong State0, ulong State1, ulong State2, ulong State3);
