using System;

/// <summary>One shown result: which throw it was, its face, the wave it changes and whether it was rerolled.</summary>
public sealed class DiceRoll
{
    /// <summary>1 for the first dice wave of the map, 2 for the second, and so on.</summary>
    public int Number { get; private set; }

    public DiceFace Face { get; private set; }
    public int AffectedWave { get; private set; }
    public bool Rerolled { get; private set; }

    public WaveModifier Modifier { get { return WaveModifier.For(Face); } }

    public DiceRoll(int number, DiceFace face, int affectedWave, bool rerolled)
    {
        Number = number;
        Face = face;
        AffectedWave = affectedWave;
        Rerolled = rerolled;
    }
}

/// <summary>
/// Campaign only: when the die rolls and which wave it changes. Plain C#; waves count from 1. A roll when wave N starts
/// changes wave N+1. The last (boss) wave is never changed. It never touches money or objects: the caller pays
/// <see cref="RerollCost"/> when <see cref="TryReroll"/> succeeds, and applies <see cref="WaveModifier.SupplyMoney"/> and
/// <see cref="WaveModifier.RepairsTurrets"/> once for each roll handed out. A Supply drop is used the moment it is shown,
/// so it cannot be rerolled.
/// </summary>
public sealed class WaveDice
{
    public const int RerollCost = 40;

    private static readonly int[] DefaultRollWaves = { 2, 5, 8 };

    private readonly Func<int, int, DiceFace> throwDie;
    private readonly int[] rollWaves;
    private readonly DiceRoll[] rolls;
    private readonly int waveCount;
    private int startedWave;

    /// <summary>The result that can still be seen coming and rerolled; null if there is none.</summary>
    public DiceRoll Pending { get; private set; }

    /// <param name="waveCount">Waves in the map; the last one is the boss wave.</param>
    /// <param name="rollWaves">Waves whose start rolls the die; null means 2, 5 and 8, empty means no dice.</param>
    public WaveDice(RunRandom random, int waveCount, int[] rollWaves = null)
        : this(SeededThrow(random), waveCount, rollWaves)
    {
    }

    private WaveDice(Func<int, int, DiceFace> throwDie, int waveCount, int[] waves)
    {
        if (waveCount < 1) throw new ArgumentOutOfRangeException(nameof(waveCount));
        this.throwDie = throwDie;
        this.waveCount = waveCount;
        rollWaves = (int[])(waves ?? DefaultRollWaves).Clone();
        for (int i = 0; i < rollWaves.Length; i++)
        {
            if (rollWaves[i] < 1 || (i > 0 && rollWaves[i] <= rollWaves[i - 1]))
                throw new ArgumentException("Roll waves must be positive and ascending.", nameof(waves));
        }
        rolls = new DiceRoll[rollWaves.Length];
    }

    /// <summary>For tests and balance runs: every throw, rerolls included, shows <paramref name="face"/>.</summary>
    public static WaveDice Forced(DiceFace face, int waveCount, int[] rollWaves = null)
    {
        WaveModifier.For(face); // rejects a face that does not exist
        return new WaveDice((number, reroll) => face, waveCount, rollWaves);
    }

    private static Func<int, int, DiceFace> SeededThrow(RunRandom random)
    {
        if (random == null) throw new ArgumentNullException(nameof(random));
        return (number, reroll) => (DiceFace)random.Die(number, reroll);
    }

    /// <summary>
    /// Call once when a wave starts, in order. It closes the reroll of the result for this wave and returns the new roll,
    /// or null when this wave does not roll. A repeated or earlier wave does nothing.
    /// </summary>
    public DiceRoll StartWave(int wave)
    {
        if (wave <= startedWave) return null;
        startedWave = wave;
        if (Pending != null && Pending.AffectedWave <= wave) Pending = null;

        int index = Array.IndexOf(rollWaves, wave);
        if (index < 0 || wave + 1 >= waveCount) return null;
        rolls[index] = new DiceRoll(index + 1, throwDie(index + 1, 0), wave + 1, false);
        Pending = rolls[index];
        return Pending;
    }

    /// <summary>The shown result for a wave, or null for a normal wave or one not rolled yet.</summary>
    public DiceRoll RollFor(int wave)
    {
        return Array.Find(rolls, r => r != null && r.AffectedWave == wave);
    }

    /// <summary>What to apply to the robots of a wave.</summary>
    public WaveModifier ModifierFor(int wave)
    {
        DiceRoll roll = RollFor(wave);
        return roll == null ? WaveModifier.None : roll.Modifier;
    }

    public bool CanReroll(int money)
    {
        return Pending != null && !Pending.Rerolled && Pending.Face != DiceFace.SupplyDrop && money >= RerollCost;
    }

    /// <summary>Rerolls the pending result once. The caller takes <see cref="RerollCost"/> only if this is true.</summary>
    public bool TryReroll(int money, out DiceRoll result)
    {
        result = null;
        if (!CanReroll(money)) return false;
        result = new DiceRoll(Pending.Number, throwDie(Pending.Number, 1), Pending.AffectedWave, true);
        rolls[Pending.Number - 1] = result;
        Pending = result;
        return true;
    }
}
