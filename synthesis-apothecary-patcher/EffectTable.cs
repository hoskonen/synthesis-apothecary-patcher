using Mutagen.Bethesda.Plugins;

namespace SynthesisApothecaryPatcher;

// Author: hoskope
//
// Apothecary's rules, derived from its INGR/ALCH overrides compared with the vanilla records
// (Apothecary 1.4, survey 2026-12-13):
//  - Ingredients: one fixed (magnitude, duration) per effect, whatever the vanilla value was
//    (e.g. every Restore Health ingredient is 0.96/s for 10 s). Only Jarrin Root (4.4) differs.
//  - Potions/poisons: tiered. Tier n of vanilla maps to a fixed Apothecary value, which this
//    patcher turns into piecewise-linear ladders keyed on the vanilla magnitude (or duration).
//  - Twelve vanilla effects are reused for other meanings (see Reused below).

public enum EffectGroup
{
    /// <summary>Restore Health/Magicka/Stamina: instant in vanilla, per second in Apothecary.</summary>
    Restore,
    /// <summary>Damage Health/Magicka/Stamina: instant in vanilla, poison over time in Apothecary.</summary>
    Damage,
    /// <summary>Paralysis: duration only in vanilla (mag 0), "targets up to level mag" in Apothecary.</summary>
    Paralysis,
    /// <summary>A vanilla effect Apothecary reuses for another meaning (other actor value or archetype).</summary>
    Reused,
    /// <summary>Same mechanic, only Apothecary's numbers differ (Fortify, Resist, Weakness, Fear...).</summary>
    Other,
}

public sealed record EffectInfo(
    FormKey FormKey,
    string Name,
    EffectGroup Group,
    float IngredientMagnitude,
    int IngredientDuration,
    string? VanillaMeaning = null);

public static class EffectTable
{
    private static readonly ModKey Skyrim = ModKey.FromFileName("Skyrim.esm");
    private static readonly ModKey Dragonborn = ModKey.FromFileName("Dragonborn.esm");
    public static readonly ModKey Apothecary = ModKey.FromFileName("Apothecary.esp");

    private static EffectInfo E(uint id, string name, EffectGroup g, float mag, int dur, string? was = null, ModKey? mod = null)
        => new(new FormKey(mod ?? Skyrim, id), name, g, mag, dur, was);

    public static readonly IReadOnlyList<EffectInfo> All = new[]
    {
        E(0x03EB15, "Restore Health", EffectGroup.Restore, 0.96f, 10),
        E(0x03EB16, "Restore Stamina", EffectGroup.Restore, 0.96f, 10),
        E(0x03EB17, "Restore Magicka", EffectGroup.Restore, 0.96f, 10),
        E(0x03EB42, "Damage Health", EffectGroup.Damage, 0.44f, 10),
        E(0x03A2B6, "Damage Magicka", EffectGroup.Damage, 0.88f, 10),
        E(0x03A2C6, "Damage Stamina", EffectGroup.Damage, 0.88f, 10),
        E(0x073F30, "Paralysis", EffectGroup.Paralysis, 3.33f, 10),

        E(0x03EB18, "Fortify Sneak Attacks", EffectGroup.Reused, 3.33f, 60, "Fortify Alchemy"),
        E(0x03EB1D, "Fortify Unarmed", EffectGroup.Reused, 3.33f, 60, "Fortify Smithing"),
        E(0x03EB1E, "Fortify Shouts", EffectGroup.Reused, 3.33f, 60, "Fortify Heavy Armor"),
        E(0x03EB1F, "Fortify Armor Rating", EffectGroup.Reused, 6.67f, 300, "Fortify Light Armor"),
        E(0x03EB29, "Fortify Power Attacks", EffectGroup.Reused, 3.33f, 60, "Fortify Enchanting"),
        E(0x073F23, "Calm", EffectGroup.Reused, 3.33f, 30, "Ravage Stamina"),
        E(0x073F25, "Burden", EffectGroup.Reused, 3.33f, 60, "Slow"),
        E(0x073F26, "Damage Weapon", EffectGroup.Reused, 3.33f, 60, "Ravage Health"),
        E(0x073F27, "Damage Armor", EffectGroup.Reused, 19.95f, 60, "Ravage Magicka"),
        E(0x073F2B, "Silence", EffectGroup.Reused, 3.33f, 30, "Damage Magicka Regen"),
        E(0x073F2C, "Command", EffectGroup.Reused, 3.33f, 30, "Damage Stamina Regen"),
        E(0x073F51, "Reflect Damage", EffectGroup.Reused, 2.67f, 60, "Weakness to Magic"),

        E(0x039E51, "Resist Magic", EffectGroup.Other, 1.67f, 300),
        E(0x03EAEA, "Resist Fire", EffectGroup.Other, 3.33f, 60),
        E(0x03EAEB, "Resist Frost", EffectGroup.Other, 3.33f, 60),
        E(0x03EAEC, "Resist Shock", EffectGroup.Other, 3.33f, 60),
        E(0x090041, "Resist Poison", EffectGroup.Other, 3.33f, 60),
        E(0x03EAF3, "Fortify Health", EffectGroup.Other, 2.67f, 300),
        E(0x03EAF8, "Fortify Magicka", EffectGroup.Other, 2.67f, 300),
        E(0x03EAF9, "Fortify Stamina", EffectGroup.Other, 2.67f, 300),
        E(0x03EB01, "Fortify Carry Weight", EffectGroup.Other, 6.67f, 300),
        E(0x03EB06, "Fortify Health Regen", EffectGroup.Other, 2.67f, 300),
        E(0x03EB07, "Fortify Magicka Regen", EffectGroup.Other, 2.67f, 300),
        E(0x03EB08, "Fortify Stamina Regen", EffectGroup.Other, 2.67f, 300),
        E(0x03EB19, "Fortify One-handed", EffectGroup.Other, 3.33f, 60),
        E(0x03EB1A, "Fortify Two-handed", EffectGroup.Other, 3.33f, 60),
        E(0x03EB1B, "Fortify Marksman", EffectGroup.Other, 3.33f, 60),
        E(0x03EB1C, "Fortify Block", EffectGroup.Other, 3.33f, 60),
        E(0x03EB20, "Fortify Pickpocket", EffectGroup.Other, 3.33f, 60),
        E(0x03EB21, "Fortify Lockpicking", EffectGroup.Other, 3.33f, 60),
        E(0x03EB22, "Fortify Sneak", EffectGroup.Other, 3.33f, 60),
        E(0x03EB23, "Fortify Barter", EffectGroup.Other, 1.33f, 300),
        E(0x03EB24, "Fortify Alteration", EffectGroup.Other, 6.67f, 60),
        E(0x03EB25, "Fortify Conjuration", EffectGroup.Other, 6.67f, 60),
        E(0x03EB26, "Fortify Destruction", EffectGroup.Other, 3.33f, 60),
        E(0x03EB27, "Fortify Illusion", EffectGroup.Other, 3.33f, 60),
        E(0x03EB28, "Fortify Restoration", EffectGroup.Other, 3.33f, 60),
        E(0x03EB3D, "Invisibility", EffectGroup.Other, 0f, 4),
        E(0x03AC2D, "Waterbreathing", EffectGroup.Other, 0f, 4),
        E(0x0390E1, "Waterwalking", EffectGroup.Other, 0f, 4, mod: Dragonborn),
        E(0x0AE722, "Cure Disease", EffectGroup.Other, 1f, 0),
        E(0x073F20, "Fear", EffectGroup.Other, 3.33f, 30),
        E(0x073F29, "Frenzy", EffectGroup.Other, 3.33f, 30),
        E(0x073F2D, "Weakness to Fire", EffectGroup.Other, 6.66f, 60),
        E(0x073F2E, "Weakness to Frost", EffectGroup.Other, 6.66f, 60),
        E(0x073F2F, "Weakness to Shock", EffectGroup.Other, 6.66f, 60),
        E(0x090042, "Weakness to Poison", EffectGroup.Other, 6.66f, 60),
        E(0x10AA4A, "Lingering Damage Health", EffectGroup.Other, 0.27f, 30),
        E(0x10DE5E, "Lingering Damage Stamina", EffectGroup.Other, 0.52f, 30),
        E(0x10DE5F, "Lingering Damage Magicka", EffectGroup.Other, 0.52f, 30),
    };

    public static readonly IReadOnlyDictionary<FormKey, EffectInfo> ByFormKey = All.ToDictionary(e => e.FormKey);

    // Potion ladders: vanilla instant magnitude -> Apothecary magnitude per second (10 s).
    // Anchors are Apothecary's own vanilla->Apothecary pairs (MAG_RestoreHealth01..06,
    // MAG_DamageHealth01..05, MAG_DamageMagicka/Stamina01..05, MAG_Paralyze01..05).
    public static readonly Ladder RestoreLadder =
        new(new (float, float)[] { (0, 0), (25, 5), (50, 10), (75, 15), (100, 20), (150, 25), (200, 30) }, clamp: true);
    public static readonly Ladder DamageHealthLadder =
        new(new (float, float)[] { (0, 0), (15, 2), (25, 4), (35, 6), (50, 8), (65, 10) }, clamp: false);
    public static readonly Ladder DamageMagickaLadder =
        new(new (float, float)[] { (0, 0), (30, 4), (50, 8), (70, 12), (100, 16), (130, 20) }, clamp: false);
    public static readonly Ladder DamageStaminaLadder =
        new(new (float, float)[] { (0, 0), (30, 2), (50, 4), (70, 6), (100, 8), (130, 10) }, clamp: false);
    // Paralysis potions: vanilla duration (s) -> Apothecary level, for 10 s.
    public static readonly Ladder ParalysisLadder =
        new(new (float, float)[] { (0, 0), (3, 10), (5, 20), (7, 30), (10, 40), (15, 50) }, clamp: true);

    public const int OverTimeDuration = 10;
    public const int ParalysisDuration = 10;

    public static Ladder? DamageLadderFor(FormKey fk) => fk.ID switch
    {
        0x03EB42 => DamageHealthLadder,
        0x03A2B6 => DamageMagickaLadder,
        0x03A2C6 => DamageStaminaLadder,
        _ => null,
    };
}

/// <summary>Piecewise-linear map through sorted anchor points. Past the last anchor it either
/// clamps or keeps the last anchor's ratio (y/x).</summary>
public sealed class Ladder
{
    private readonly (float X, float Y)[] _pts;
    private readonly bool _clamp;

    public Ladder((float X, float Y)[] points, bool clamp)
    {
        if (points.Length < 2) throw new ArgumentException("need at least two anchors");
        for (var i = 1; i < points.Length; i++)
            if (points[i].X <= points[i - 1].X) throw new ArgumentException("anchors must be strictly increasing");
        _pts = points;
        _clamp = clamp;
    }

    public float Map(float x)
    {
        if (x <= _pts[0].X) return _pts[0].Y;
        for (var i = 1; i < _pts.Length; i++)
        {
            var (x1, y1) = _pts[i];
            if (x <= x1)
            {
                var (x0, y0) = _pts[i - 1];
                return y0 + (y1 - y0) * (x - x0) / (x1 - x0);
            }
        }
        var last = _pts[^1];
        return _clamp ? last.Y : x * last.Y / last.X;
    }
}
