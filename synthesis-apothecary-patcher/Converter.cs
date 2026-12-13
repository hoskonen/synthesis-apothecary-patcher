namespace SynthesisApothecaryPatcher;

// Author: hoskope

public enum Outcome
{
    Unchanged,
    Changed,
    /// <summary>Not changed on purpose, but worth a line in the report.</summary>
    Reported,
}

public readonly record struct EffectResult(Outcome Outcome, float Magnitude, int Duration, string? Note = null)
{
    public static readonly EffectResult None = new(Outcome.Unchanged, 0, 0);
}

/// <summary>Pure per-effect rules: no Mutagen records, so they are easy to test.</summary>
public static class Converter
{
    private const float Epsilon = 0.005f;

    public static EffectResult Ingredient(EffectInfo info, float mag, int dur, Settings s)
    {
        if (info.Group == EffectGroup.Other && !s.IngredientOtherEffects) return EffectResult.None;
        if (Same(mag, info.IngredientMagnitude) && dur == info.IngredientDuration) return EffectResult.None;
        return new(Outcome.Changed, info.IngredientMagnitude, info.IngredientDuration);
    }

    public static EffectResult Potion(EffectInfo info, float mag, int dur)
    {
        switch (info.Group)
        {
            case EffectGroup.Restore:
                if (dur > 0)
                    return new(Outcome.Reported, mag, dur, "already over time, left as is");
                return OverTime(EffectTable.RestoreLadder.Map(mag), mag, dur);
            case EffectGroup.Damage:
                // Vanilla instant poisons use duration 0; some mods write 1.
                if (dur > 1)
                    return new(Outcome.Reported, mag, dur, "already over time, left as is");
                return OverTime(EffectTable.DamageLadderFor(info.FormKey)!.Map(mag), mag, dur);
            case EffectGroup.Paralysis:
                if (mag >= 1)
                    return new(Outcome.Reported, mag, dur, "already has a level, left as is");
                if (dur <= 0) return EffectResult.None;
                var level = MathF.Round(EffectTable.ParalysisLadder.Map(dur), MidpointRounding.AwayFromZero);
                return new(Outcome.Changed, level, EffectTable.ParalysisDuration);
            case EffectGroup.Reused:
                return new(Outcome.Reported, mag, dur,
                    $"Apothecary reuses {info.VanillaMeaning} as {info.Name}; left as is");
            default:
                return EffectResult.None;
        }
    }

    /// <summary>A per-second magnitude for 10 s. Below 1/s it keeps the total and shortens the
    /// duration instead, because the game shows magnitudes rounded to whole numbers.</summary>
    public static EffectResult OverTime(float perSecond, float oldMag, int oldDur)
    {
        if (perSecond <= 0) return EffectResult.None;
        float mag;
        int dur;
        if (perSecond >= 1)
        {
            mag = MathF.Round(perSecond, MidpointRounding.AwayFromZero);
            dur = EffectTable.OverTimeDuration;
        }
        else
        {
            mag = 1;
            dur = Math.Max(1, (int)MathF.Round(perSecond * EffectTable.OverTimeDuration, MidpointRounding.AwayFromZero));
        }
        if (Same(mag, oldMag) && dur == oldDur) return EffectResult.None;
        return new(Outcome.Changed, mag, dur);
    }

    public static bool Same(float a, float b) => MathF.Abs(a - b) < Epsilon;
}
