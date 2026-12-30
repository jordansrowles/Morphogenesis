namespace Rowles.Morphogenesis.Random;

/// <summary>xoshiro256** seeded with SplitMix64; deterministic simulation randomness, not cryptography.</summary>
public sealed class Xoshiro256StarStar : IRandomSource
{
    /// <summary>The algorithm name recorded in results.</summary>
    public const string AlgorithmName = "xoshiro256** with SplitMix64";

    private ulong _state0;
    private ulong _state1;
    private ulong _state2;
    private ulong _state3;

    /// <summary>Creates a generator from a seed.</summary>
    /// <param name="seed">Any value, including 0.</param>
    public Xoshiro256StarStar(ulong seed)
    {
        SplitMix64 splitMix = new(seed);
        _state0 = splitMix.NextUInt64();
        _state1 = splitMix.NextUInt64();
        _state2 = splitMix.NextUInt64();
        _state3 = splitMix.NextUInt64();
    }

    /// <summary>Creates a generator that continues from a saved state.</summary>
    /// <param name="state">A state from <see cref="CaptureState"/>. It cannot be all zero.</param>
    public Xoshiro256StarStar(RandomGeneratorState state)
    {
        if ((state.State0 | state.State1 | state.State2 | state.State3) == 0)
        {
            throw new ArgumentException("The generator state cannot be all zero.", nameof(state));
        }

        (_state0, _state1, _state2, _state3) = (state.State0, state.State1, state.State2, state.State3);
    }

    /// <summary>Returns the current state. A generator built from it produces the same sequence from here on.</summary>
    public RandomGeneratorState CaptureState() => new(_state0, _state1, _state2, _state3);

    /// <summary>Returns the next 64 random bits.</summary>
    public ulong NextUInt64()
    {
        ulong result = RotateLeft(_state1 * 5, 7) * 9;
        ulong temporary = _state1 << 17;
        _state2 ^= _state0;
        _state3 ^= _state1;
        _state1 ^= _state2;
        _state0 ^= _state3;
        _state2 ^= temporary;
        _state3 = RotateLeft(_state3, 45);
        return result;
    }

    /// <inheritdoc/>
    public int NextInt(int exclusiveUpperBound)
    {
        if (exclusiveUpperBound <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(exclusiveUpperBound));
        }

        ulong bound = (ulong)exclusiveUpperBound;
        ulong threshold = unchecked(0UL - bound) % bound;
        while (true)
        {
            ulong value = NextUInt64();
            if (value >= threshold)
            {
                return checked((int)(value % bound));
            }
        }
    }

    /// <inheritdoc/>
    public double NextDouble() => (NextUInt64() >> 11) * (1.0 / 9007199254740992.0);

    private static ulong RotateLeft(ulong value, int shift) => (value << shift) | (value >> (64 - shift));

    private struct SplitMix64(ulong seed)
    {
        private ulong _state = seed;

        internal ulong NextUInt64()
        {
            ulong value = unchecked(_state += 0x9E3779B97F4A7C15UL);
            value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
            value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
            return value ^ (value >> 31);
        }
    }
}
