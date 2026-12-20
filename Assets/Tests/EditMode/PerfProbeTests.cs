using System.Linq;
using NUnit.Framework;

public class PerfProbeTests
{
    [Test]
    public void Runs_Only_When_The_Address_Asks_For_It()
    {
        Assert.IsTrue(PerfProbe.Wanted("https://example.org/game/?embed=1&perf=1"));
        Assert.IsFalse(PerfProbe.Wanted("https://example.org/game/?perf=10"));
        Assert.IsFalse(PerfProbe.Wanted("https://example.org/perf=1/"));
        Assert.IsFalse(PerfProbe.Wanted(""));
    }

    [Test]
    public void Reports_The_Mean_And_The_Slowest_One_Percent()
    {
        var frames = Enumerable.Repeat(0.01f, 99).Concat(new[] { 0.1f }).ToList();

        PerfProbe.Summarise(frames, out float mean, out float low);

        Assert.That(mean, Is.EqualTo(100f / 1.09f).Within(0.01f));
        Assert.That(low, Is.EqualTo(10f).Within(0.01f));
    }
}
