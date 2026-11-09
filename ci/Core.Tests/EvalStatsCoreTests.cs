using NUnit.Framework;

public class EvalStatsCoreTests
{
    [Test]
    public void Wilson_KnownValues()
    {
        double lo, hi;
        EvalStats.Wilson(15, 30, out lo, out hi);
        Assert.AreEqual(0.3323, lo, 1e-3);
        Assert.AreEqual(0.6677, hi, 1e-3);

        EvalStats.Wilson(0, 30, out lo, out hi);
        Assert.AreEqual(0.0, lo, 1e-9);
        Assert.AreEqual(0.1135, hi, 1e-3);

        EvalStats.Wilson(30, 30, out lo, out hi);
        Assert.AreEqual(0.8865, lo, 1e-3);
        Assert.AreEqual(1.0, hi, 1e-9);

        EvalStats.Wilson(0, 0, out lo, out hi);
        Assert.AreEqual(0.0, lo);
        Assert.AreEqual(1.0, hi);
    }

    [Test]
    public void Wilson_ContainsEstimateAndNarrowsWithN()
    {
        double lo1, hi1, lo2, hi2;
        EvalStats.Wilson(6, 10, out lo1, out hi1);
        EvalStats.Wilson(60, 100, out lo2, out hi2);
        Assert.Less(lo1, 0.6);
        Assert.Greater(hi1, 0.6);
        Assert.Less(hi2 - lo2, hi1 - lo1);
    }

    [Test]
    public void MeanAndStdError()
    {
        var v = new double[] { 2, 4, 4, 4, 5, 5, 7, 9 };
        Assert.AreEqual(5.0, EvalStats.Mean(v), 1e-12);
        // sample sd = sqrt(32/7), se = sd / sqrt(8)
        Assert.AreEqual(System.Math.Sqrt(32.0 / 7.0) / System.Math.Sqrt(8.0), EvalStats.StdError(v), 1e-12);
        Assert.AreEqual(0.0, EvalStats.StdError(new double[] { 3 }));
        Assert.AreEqual(0.0, EvalStats.Mean(new double[0]));
    }

    [Test]
    public void SelectBest_PicksMaxAndBreaksTiesByOrder()
    {
        Assert.AreEqual(2, EvalStats.SelectBest(new double[] { 1, 5, 9, 3 }));
        Assert.AreEqual(1, EvalStats.SelectBest(new double[] { 1, 9, 9, 3 }));
        Assert.AreEqual(0, EvalStats.SelectBest(new double[] { 7 }));
        Assert.Throws<System.ArgumentException>(() => EvalStats.SelectBest(new double[0]));
    }

    [Test]
    public void Overlap_Works()
    {
        Assert.IsTrue(EvalStats.Overlap(0.1, 0.4, 0.3, 0.6));
        Assert.IsFalse(EvalStats.Overlap(0.1, 0.2, 0.3, 0.6));
    }
}
