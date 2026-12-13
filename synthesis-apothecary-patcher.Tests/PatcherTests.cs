using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Noggog;

namespace SynthesisApothecaryPatcher.Tests;

[TestClass]
public sealed class PatcherTests
{
    private static readonly ModKey Skyrim = ModKey.FromFileName("Skyrim.esm");
    private static readonly ModKey Other = ModKey.FromFileName("Other.esp");
    private static readonly FormKey RestoreHealth = new(Skyrim, 0x03EB15);
    private static readonly FormKey Command = new(Skyrim, 0x073F2C);

    private static Effect Eff(FormKey mgef, float mag, int dur) => new()
    {
        BaseEffect = mgef.ToNullableLink<IMagicEffectGetter>(),
        Data = new EffectData { Magnitude = mag, Duration = dur },
    };

    private static Ingestible Potion(uint id, Ingestible.Flag flags, params Effect[] effects) =>
        new(new FormKey(Other, id), SkyrimRelease.SkyrimSE)
        {
            EditorID = $"Potion{id:X}",
            Name = "A potion",
            Flags = flags,
            Effects = new ExtendedList<Effect>(effects),
        };

    private static Summary Run(SkyrimMod patch, Settings s, IReadOnlySet<FormKey>? apo = null, params Ingestible[] potions)
        => Patcher.Run(Array.Empty<Winner<IIngredientGetter>>(),
            potions.Select(p => new Winner<IIngestibleGetter>(p, Other)),
            apo ?? new HashSet<FormKey>(), patch, s, TextWriter.Null);

    [TestMethod]
    public void ConvertsRestoreAndLeavesReusedEffect()
    {
        var patch = new SkyrimMod(ModKey.FromFileName("Patch.esp"), SkyrimRelease.SkyrimSE);
        var src = Potion(0x800, 0, Eff(RestoreHealth, 50, 0), Eff(Command, 100, 30));
        var sum = Run(patch, new Settings(), null, src);

        Assert.AreEqual(1, sum.PotionsChanged);
        Assert.AreEqual(1, sum.Reported);
        var o = patch.Ingestibles.Single();
        Assert.AreEqual(10f, o.Effects[0].Data!.Magnitude);
        Assert.AreEqual(10, o.Effects[0].Data!.Duration);
        Assert.AreEqual(100f, o.Effects[1].Data!.Magnitude);
        Assert.AreEqual(50f, src.Effects[0].Data!.Magnitude, "input record must not be mutated");
    }

    [TestMethod]
    public void SkipsFoodApothecaryRecordsAndDryRun()
    {
        var patch = new SkyrimMod(ModKey.FromFileName("Patch.esp"), SkyrimRelease.SkyrimSE);
        var food = Potion(0x801, Ingestible.Flag.FoodItem, Eff(RestoreHealth, 5, 0));
        var apoEdited = Potion(0x802, 0, Eff(RestoreHealth, 25, 0));
        var sum = Run(patch, new Settings { ConvertFood = false }, new HashSet<FormKey> { apoEdited.FormKey }, food, apoEdited);
        Assert.AreEqual(1, sum.SkippedFood);
        Assert.AreEqual(1, sum.SkippedApothecary);
        Assert.AreEqual(1, sum.SkippedApothecaryLoses);
        Assert.AreEqual(0, patch.Ingestibles.Count);

        var dry = Run(patch, new Settings { DryRun = true }, null, Potion(0x803, 0, Eff(RestoreHealth, 25, 0)));
        Assert.AreEqual(1, dry.PotionsChanged);
        Assert.AreEqual(0, patch.Ingestibles.Count);
    }

    [TestMethod]
    public void ConvertsFoodByDefault()
    {
        var patch = new SkyrimMod(ModKey.FromFileName("Patch.esp"), SkyrimRelease.SkyrimSE);
        var sum = Run(patch, new Settings(), null, Potion(0x805, Ingestible.Flag.FoodItem, Eff(RestoreHealth, 25, 0)));
        Assert.AreEqual(1, sum.FoodChanged);
        Assert.AreEqual(5f, patch.Ingestibles.Single().Effects[0].Data!.Magnitude);
    }

    [TestMethod]
    public void SkipsUnnamedPotion()
    {
        var patch = new SkyrimMod(ModKey.FromFileName("Patch.esp"), SkyrimRelease.SkyrimSE);
        var p = Potion(0x804, 0, Eff(RestoreHealth, 25, 0));
        p.Name = null;
        Assert.AreEqual(1, Run(patch, new Settings(), null, p).SkippedUnnamed);
        Assert.AreEqual(0, patch.Ingestibles.Count);
    }

    [TestMethod]
    public void EffectTableHasNoDuplicates()
        => Assert.AreEqual(EffectTable.All.Count, EffectTable.ByFormKey.Count);
}
