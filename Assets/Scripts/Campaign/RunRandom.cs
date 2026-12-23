using System;

/// <summary>
/// Campaign only: the seeded randomness of one run. Plain C#. It keeps no state: a die face depends only on the seed,
/// the roll number and the reroll, never on the order of calls, timing or UnityEngine.Random. The hash is our own
/// (SplitMix64), so a seed gives the same rolls on every platform and runtime.
/// </summary>
public sealed class RunRandom
{
    public const int Faces = 6;

    public int Seed { get; private set; }

    public RunRandom(int seed) { Seed = seed; }

    /// <summary>A die face, 1 to 6. <paramref name="roll"/> counts from 1; <paramref name="reroll"/> is 0 for the first throw.</summary>
    public int Die(int roll, int reroll = 0)
    {
        if (roll < 1) throw new ArgumentOutOfRangeException(nameof(roll));
        if (reroll < 0 || reroll > byte.MaxValue) throw new ArgumentOutOfRangeException(nameof(reroll));
        unchecked
        {
            ulong x = ((ulong)(uint)Seed << 32) | ((ulong)(uint)roll << 8) | (uint)reroll;
            x += 0x9E3779B97F4A7C15UL;
            x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
            x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
            x ^= x >> 31;
            return (int)(x % Faces) + 1;
        }
    }
}
