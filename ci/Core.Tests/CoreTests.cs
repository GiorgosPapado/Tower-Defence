using System;
using NUnit.Framework;

// Pure-C# subset of Assets/Tests/EditMode/AiTests.cs (the tests there need Unity scene objects).
public class CoreTests
{
    [Test]
    public void MlpPolicy_ParameterCount_MatchesLayout()
    {
        var mlp = new MlpPolicy();
        int expected = MlpPolicy.DefaultHidden * BuilderSpec.ObsSize + MlpPolicy.DefaultHidden
                     + BuilderSpec.ActionCount * MlpPolicy.DefaultHidden + BuilderSpec.ActionCount;
        Assert.AreEqual(expected, mlp.ParamCount());
        Assert.AreEqual(expected, mlp.GetParameters().Length);
    }

    [Test]
    public void MlpPolicy_SameSeed_SameWeights()
    {
        var a = MlpPolicy.CreateRandom(9);
        var b = MlpPolicy.CreateRandom(9);
        var c = MlpPolicy.CreateRandom(10);
        CollectionAssert.AreEqual(a.GetParameters(), b.GetParameters());
        CollectionAssert.AreNotEqual(a.GetParameters(), c.GetParameters());
    }

    [Test]
    public void MlpPolicy_IgnoresHugeLogitOnMaskedAction()
    {
        var mlp = new MlpPolicy();
        float[] p = mlp.GetParameters();
        int b2 = p.Length - BuilderSpec.ActionCount;
        p[b2 + 5] = 1e6f;
        p[b2 + 7] = 1f;
        mlp.SetParameters(p);

        var obs = new float[BuilderSpec.ObsSize];
        var mask = new bool[BuilderSpec.ActionCount];
        mask[0] = true;
        mask[7] = true;
        Assert.AreEqual(7, mlp.Act(obs, mask), "must pick the best *valid* action");

        mask[7] = false;
        Assert.AreEqual(BuilderSpec.WaitAction, mlp.Act(obs, mask));
    }

    [Test]
    public void RandomPolicy_IsSeededAndDeterministic()
    {
        var obs = new float[BuilderSpec.ObsSize];
        var mask = new bool[BuilderSpec.ActionCount];
        for (int i = 0; i < mask.Length; i += 2) mask[i] = true;

        var a = new RandomPolicy(42);
        var b = new RandomPolicy(42);
        var c = new RandomPolicy(43);
        bool differs = false;
        for (int i = 0; i < 50; i++)
        {
            int x = a.Act(obs, mask);
            Assert.AreEqual(x, b.Act(obs, mask));
            if (x != c.Act(obs, mask)) differs = true;
        }
        Assert.IsTrue(differs, "different seeds should give different action streams");
    }

    private static float Quadratic(float[] x, float[] target)
    {
        float s = 0f;
        for (int i = 0; i < x.Length; i++)
        {
            float d = x[i] - target[i];
            s -= d * d;
        }
        return s;   // maximum 0 at x == target
    }

    [Test]
    public void EvolutionStrategy_MaximisesAToyQuadratic()
    {
        const int dim = 10;
        var target = new float[dim];
        for (int i = 0; i < dim; i++) target[i] = 1f;
        var start = new float[dim];

        var es = new EvolutionStrategy(start, seed: 7, populationSize: 24, sigma: 0.1f, learningRate: 0.05f);
        float initial = Quadratic(es.GetTheta(), target);
        float gap = 0f - initial;   // optimum is 0

        for (int g = 0; g < 50; g++)
            es.Step(x => Quadratic(x, target));

        float final = Quadratic(es.GetTheta(), target);
        float recovered = (final - initial) / gap;
        Assert.AreEqual(50, es.Generation);
        Assert.Greater(recovered, 0.9f, "ES closed only " + recovered * 100f + "% of the gap (initial " + initial + ", final " + final + ")");
    }

    [Test]
    public void EvolutionStrategy_SameSeed_SameTrajectory()
    {
        var target = new float[] { 1f, -2f, 0.5f };
        var a = new EvolutionStrategy(new float[3], seed: 3, populationSize: 8);
        var b = new EvolutionStrategy(new float[3], seed: 3, populationSize: 8);
        var c = new EvolutionStrategy(new float[3], seed: 4, populationSize: 8);
        for (int g = 0; g < 10; g++)
        {
            a.Step(x => Quadratic(x, target));
            b.Step(x => Quadratic(x, target));
            c.Step(x => Quadratic(x, target));
        }
        CollectionAssert.AreEqual(a.GetTheta(), b.GetTheta());
        CollectionAssert.AreNotEqual(a.GetTheta(), c.GetTheta());
    }

    [Test]
    public void EvolutionStrategy_Ask_IsAntithetic()
    {
        var theta0 = new float[] { 1f, 2f, 3f, 4f };
        var es = new EvolutionStrategy(theta0, seed: 1, populationSize: 6, sigma: 0.2f);
        float[][] pop = es.Ask();
        Assert.AreEqual(6, pop.Length);
        for (int k = 0; k < 3; k++)
            for (int j = 0; j < theta0.Length; j++)
                Assert.AreEqual(2f * theta0[j], pop[2 * k][j] + pop[2 * k + 1][j], 1e-5f, "pair " + k + " must mirror around theta");
        Assert.AreNotEqual(pop[0][0], pop[2][0]);
    }

    [Test]
    public void EvolutionStrategy_CenteredRanks_AreScaleInvariantAndHandleTies()
    {
        float[] r = EvolutionStrategy.CenteredRanks(new[] { 10f, -5f, 3f, 1000f });
        float[] expected = { 1f / 6f, -0.5f, -1f / 6f, 0.5f };   // ranks of 4 values: -0.5, -1/6, 1/6, 0.5
        for (int i = 0; i < expected.Length; i++) Assert.AreEqual(expected[i], r[i], 1e-6f);

        float[] ties = EvolutionStrategy.CenteredRanks(new[] { 1f, 1f, 1f });
        foreach (float v in ties) Assert.AreEqual(0f, v, 1e-6f);

        Assert.Throws<ArgumentException>(() => new EvolutionStrategy(new float[2], 1, populationSize: 3));
        var es = new EvolutionStrategy(new float[2], 1, populationSize: 4);
        es.Ask();
        Assert.Throws<ArgumentException>(() => es.Tell(new float[3]));
    }
}
