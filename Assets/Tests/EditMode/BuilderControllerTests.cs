using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class BuilderControllerTests
{
    [Test]
    public void Missing_Resource_Falls_Back_To_Heuristic()
    {
        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("not found"));
        IBuilderPolicy p = BuilderController.LoadPolicyOrFallback("no_such_policy_resource");
        Assert.IsInstanceOf<HeuristicPolicy>(p);
    }

    [TestCase("")]
    [TestCase("not json at all {{{")]
    [TestCase("{\"type\":\"mlp\",\"weightBits\":[1,2,3]}")]
    public void Garbage_Json_Falls_Back_To_Heuristic(string json)
    {
        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("invalid"));
        IBuilderPolicy p = BuilderController.ParseOrFallback(json, "test");
        Assert.IsInstanceOf<HeuristicPolicy>(p);
    }

    [Test]
    public void Shipped_Policy_Resource_Loads_As_Mlp()
    {
        IBuilderPolicy p = BuilderController.LoadPolicyOrFallback(BuilderController.PolicyResource);
        Assert.IsInstanceOf<MlpPolicy>(p);
    }

    [Test]
    public void Toggle_Flips_Enabled_And_Label()
    {
        var go = new GameObject("ctl");
        try
        {
            var c = go.AddComponent<BuilderController>();
            Assert.IsFalse(c.Enabled);
            Assert.AreEqual("AI: OFF", c.Label);
            c.Toggle();
            Assert.IsTrue(c.Enabled);
            Assert.AreEqual("AI: ON", c.Label);
            c.Toggle();
            Assert.IsFalse(c.Enabled);
            Assert.AreEqual("AI: OFF", c.Label);
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }

    [TestCase(int.MaxValue)]
    [TestCase(1 << 30)]
    [TestCase(PolicyIO.MaxHidden + 1)]
    [TestCase(-5)]
    public void Hostile_Hidden_Size_Is_Rejected_Without_Overflow(int hidden)
    {
        string json = "{\"type\":\"mlp\",\"formatVersion\":" + PolicyIO.FormatVersion
            + ",\"specVersion\":" + BuilderSpec.SpecVersion + ",\"layoutHash\":\"" + BuilderSpec.LayoutHash() + "\",\"obsSize\":" + BuilderSpec.ObsSize
            + ",\"hidden\":" + hidden + ",\"actions\":" + BuilderSpec.ActionCount + ",\"weightBits\":[]}";
        var e = Assert.Throws<System.FormatException>(() => PolicyIO.FromJson(json));
        StringAssert.Contains("weight count", e.Message);
        Assert.GreaterOrEqual(MlpPolicy.ParamCount(BuilderSpec.ObsSize, int.MaxValue, BuilderSpec.ActionCount), 0);
    }

    [Test]
    public void Saved_Policy_Carries_The_Current_LayoutHash()
    {
        string json = PolicyIO.ToJson(new MlpPolicy(), null);
        StringAssert.Contains("\"layoutHash\":\"" + BuilderSpec.LayoutHash() + "\"", json);
        Assert.IsNotNull(PolicyIO.FromJson(json));
    }

    [Test]
    public void Wrong_LayoutHash_Is_Rejected_And_Controller_Falls_Back_With_Warning()
    {
        string good = PolicyIO.ToJson(new MlpPolicy(), null);
        string bad = good.Replace(BuilderSpec.LayoutHash(), "deadbeef");
        Assert.AreNotEqual(good, bad);
        var e = Assert.Throws<System.FormatException>(() => PolicyIO.FromJson(bad));
        StringAssert.Contains("layoutHash", e.Message);

        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("layoutHash"));
        Assert.IsInstanceOf<HeuristicPolicy>(BuilderController.ParseOrFallback(bad, "test"));
    }

    [Test]
    public void Missing_LayoutHash_Is_Rejected()
    {
        string noHash = PolicyIO.ToJson(new MlpPolicy(), null).Replace("\"layoutHash\":\"" + BuilderSpec.LayoutHash() + "\",", "");
        Assert.Throws<System.FormatException>(() => PolicyIO.FromJson(noHash));
    }
}
