using Mutagen.Bethesda.Plugins;

namespace SynthesisApothecaryPatcher.Tests;

[TestClass]
public sealed class ConverterTests
{
    private static readonly ModKey Skyrim = ModKey.FromFileName("Skyrim.esm");
    private static EffectInfo Fx(uint id) => EffectTable.ByFormKey[new FormKey(Skyrim, id)];
    private static readonly EffectInfo RestoreHealth = Fx(0x03EB15);
    private static readonly EffectInfo DamageHealth = Fx(0x03EB42);
    private static readonly EffectInfo DamageStamina = Fx(0x03A2C6);
    private static readonly EffectInfo Paralysis = Fx(0x073F30);
    private static readonly EffectInfo Command = Fx(0x073F2C);
    private static readonly EffectInfo FortifyHealth = Fx(0x03EAF3);

    // Apothecary's own vanilla -> Apothecary pairs must come out of the ladders unchanged.
    [DataTestMethod]
    [DataRow(25f, 5f)] [DataRow(50f, 10f)] [DataRow(75f, 15f)] [DataRow(100f, 20f)] [DataRow(150f, 25f)] [DataRow(9999f, 30f)]
    public void RestorePotionMatchesApothecaryTiers(float vanilla, float perSecond)
    {
        var r = Converter.Potion(RestoreHealth, vanilla, 0);
        Assert.AreEqual(Outcome.Changed, r.Outcome);
        Assert.AreEqual(perSecond, r.Magnitude);
        Assert.AreEqual(10, r.Duration);
    }

    [DataTestMethod]
    [DataRow(15f, 2f)] [DataRow(25f, 4f)] [DataRow(35f, 6f)] [DataRow(50f, 8f)] [DataRow(65f, 10f)]
    public void DamageHealthPoisonMatchesApothecaryTiers(float vanilla, float perSecond)
    {
        var r = Converter.Potion(DamageHealth, vanilla, 0);
        Assert.AreEqual(perSecond, r.Magnitude);
        Assert.AreEqual(10, r.Duration);
    }

    [DataTestMethod]
    [DataRow(3, 10f)] [DataRow(5, 20f)] [DataRow(7, 30f)] [DataRow(10, 40f)] [DataRow(15, 50f)]
    public void ParalysisPotionGetsLevelFromDuration(int vanillaDuration, float level)
    {
        var r = Converter.Potion(Paralysis, 0, vanillaDuration);
        Assert.AreEqual(Outcome.Changed, r.Outcome);
        Assert.AreEqual(level, r.Magnitude);
        Assert.AreEqual(10, r.Duration);
    }

    [TestMethod]
    public void SmallPerSecondKeepsTotalWithShorterDuration()
    {
        // Heritage impure side effect: Damage Stamina 5 instant -> 0.33/s -> 1/s for 3 s.
        var r = Converter.Potion(DamageStamina, 5, 0);
        Assert.AreEqual(1f, r.Magnitude);
        Assert.AreEqual(3, r.Duration);
    }

    [TestMethod]
    public void TimedRestoreAndLevelledParalysisAreOnlyReported()
    {
        Assert.AreEqual(Outcome.Reported, Converter.Potion(RestoreHealth, 5, 10).Outcome);
        Assert.AreEqual(Outcome.Reported, Converter.Potion(Paralysis, 30, 10).Outcome);
    }

    [TestMethod]
    public void ReusedEffectOnPotionIsReportedNotChanged()
    {
        var r = Converter.Potion(Command, 100, 30);
        Assert.AreEqual(Outcome.Reported, r.Outcome);
        StringAssert.Contains(r.Note, "Damage Stamina Regen");
    }

    [TestMethod]
    public void PotionOtherEffectsAreLeftAlone()
        => Assert.AreEqual(Outcome.Unchanged, Converter.Potion(FortifyHealth, 20, 60).Outcome);

    [TestMethod]
    public void IngredientGetsApothecaryConstant()
    {
        var s = new Settings();
        var r = Converter.Ingredient(RestoreHealth, 5, 0, s);
        Assert.AreEqual((Outcome.Changed, 0.96f, 10), (r.Outcome, r.Magnitude, r.Duration));
        r = Converter.Ingredient(Paralysis, 0, 2, s);
        Assert.AreEqual((Outcome.Changed, 3.33f, 10), (r.Outcome, r.Magnitude, r.Duration));
        r = Converter.Ingredient(Command, 100, 5, s);
        Assert.AreEqual((Outcome.Changed, 3.33f, 30), (r.Outcome, r.Magnitude, r.Duration));
        Assert.AreEqual(Outcome.Unchanged, Converter.Ingredient(RestoreHealth, 0.96f, 10, s).Outcome);
    }

    [TestMethod]
    public void IngredientOtherEffectsFollowSetting()
    {
        Assert.AreEqual(Outcome.Unchanged, Converter.Ingredient(FortifyHealth, 5, 300, new Settings()).Outcome);
        var r = Converter.Ingredient(FortifyHealth, 5, 300, new Settings { IngredientOtherEffects = true });
        Assert.AreEqual((Outcome.Changed, 2.67f, 300), (r.Outcome, r.Magnitude, r.Duration));
    }
}
