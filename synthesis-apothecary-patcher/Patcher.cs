using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;

namespace SynthesisApothecaryPatcher;

// Author: hoskope

/// <summary>A winning record and the plugin it wins from.</summary>
public readonly record struct Winner<T>(T Record, ModKey WinningMod);

public sealed class Summary
{
    public int IngredientsInspected, PotionsInspected;
    public int IngredientsChanged, PotionsChanged, FoodChanged, EffectsChanged;
    public int SkippedApothecary, SkippedApothecaryLoses, SkippedFood, SkippedUnnamed, SkippedExcluded;
    public int Reported;
    public bool DryRun;

    public override string ToString() =>
        $"Apothecary patcher{(DryRun ? " (dry run, nothing written)" : "")}: " +
        $"ingredients {IngredientsChanged}/{IngredientsInspected} changed, potions/poisons/food {PotionsChanged}/{PotionsInspected} changed " +
        $"(of which food {FoodChanged}), " +
        $"{EffectsChanged} effects. Skipped: Apothecary's records {SkippedApothecary} " +
        $"(of which Apothecary loses {SkippedApothecaryLoses}), food {SkippedFood}, unnamed {SkippedUnnamed}, " +
        $"excluded {SkippedExcluded}. Reported, not changed: {Reported} effects.";
}

public static class Patcher
{
    private sealed record Plan(int Index, EffectInfo Info, float OldMag, int OldDur, EffectResult Result);

    public static Summary Run(
        IEnumerable<Winner<IIngredientGetter>> ingredients,
        IEnumerable<Winner<IIngestibleGetter>> potions,
        IReadOnlySet<FormKey> apothecaryRecords,
        ISkyrimMod patch, Settings s, TextWriter log)
    {
        var sum = new Summary { DryRun = s.DryRun };
        var excluded = s.ExcludedMods.ToHashSet();

        if (s.ConvertIngredients)
        {
            foreach (var (rec, winner) in ingredients)
            {
                if (rec.IsDeleted) continue;
                sum.IngredientsInspected++;
                if (Skip(rec, winner, apothecaryRecords, excluded, sum, log, s, "INGR")) continue;
                var plans = PlanEffects(rec.Effects, (info, mag, dur) => Converter.Ingredient(info, mag, dur, s));
                if (Apply(plans, "INGR", rec, winner, sum, log, s))
                {
                    sum.IngredientsChanged++;
                    if (!s.DryRun) Write(patch.Ingredients.GetOrAddAsOverride(rec).Effects, plans);
                }
            }
        }

        if (s.ConvertPotions)
        {
            foreach (var (rec, winner) in potions)
            {
                if (rec.IsDeleted) continue;
                sum.PotionsInspected++;
                var food = rec.Flags.HasFlag(Ingestible.Flag.FoodItem);
                if (food && !s.ConvertFood) { sum.SkippedFood++; continue; }
                var kind = food ? "FOOD" : rec.Flags.HasFlag(Ingestible.Flag.Poison) ? "POISON" : "POTION";
                if (Skip(rec, winner, apothecaryRecords, excluded, sum, log, s, kind)) continue;
                var plans = PlanEffects(rec.Effects, Converter.Potion);
                if (plans.Count > 0 && s.SkipUnnamedPotions && string.IsNullOrWhiteSpace(rec.Name?.String))
                {
                    sum.SkippedUnnamed++;
                    if (s.VerboseLogging) log.WriteLine($"  skip {kind} {Label(rec, winner)}: no name");
                    continue;
                }
                if (Apply(plans, kind, rec, winner, sum, log, s))
                {
                    sum.PotionsChanged++;
                    if (food) sum.FoodChanged++;
                    if (!s.DryRun) Write(patch.Ingestibles.GetOrAddAsOverride(rec).Effects, plans);
                }
            }
        }

        log.WriteLine(sum);
        return sum;
    }

    private static bool Skip(ISkyrimMajorRecordGetter rec, ModKey winner, IReadOnlySet<FormKey> apothecary,
        HashSet<ModKey> excluded, Summary sum, TextWriter log, Settings s, string kind)
    {
        if (rec.FormKey.ModKey == EffectTable.Apothecary || winner == EffectTable.Apothecary || apothecary.Contains(rec.FormKey))
        {
            sum.SkippedApothecary++;
            if (winner != EffectTable.Apothecary)
            {
                // Apothecary has its own values for this record but another plugin wins: a patch's job, not ours.
                sum.SkippedApothecaryLoses++;
                if (s.VerboseLogging) log.WriteLine($"  skip {kind} {Label(rec, winner)}: Apothecary edits it but loses");
            }
            return true;
        }
        if (excluded.Contains(rec.FormKey.ModKey) || excluded.Contains(winner))
        {
            sum.SkippedExcluded++;
            return true;
        }
        return false;
    }

    private static List<Plan> PlanEffects(IReadOnlyList<IEffectGetter> effects, Func<EffectInfo, float, int, EffectResult> rule)
    {
        var plans = new List<Plan>();
        for (var i = 0; i < effects.Count; i++)
        {
            var e = effects[i];
            if (e.Data is not { } d || !EffectTable.ByFormKey.TryGetValue(e.BaseEffect.FormKey, out var info)) continue;
            var r = rule(info, d.Magnitude, d.Duration);
            if (r.Outcome != Outcome.Unchanged) plans.Add(new(i, info, d.Magnitude, d.Duration, r));
        }
        return plans;
    }

    /// <summary>Logs the plan; true when it changes anything.</summary>
    private static bool Apply(List<Plan> plans, string kind, ISkyrimMajorRecordGetter rec, ModKey winner,
        Summary sum, TextWriter log, Settings s)
    {
        var changed = false;
        foreach (var p in plans)
        {
            if (p.Result.Outcome == Outcome.Changed)
            {
                changed = true;
                sum.EffectsChanged++;
                if (s.VerboseLogging)
                    log.WriteLine($"  {kind} {Label(rec, winner)}: {p.Info.Name} {p.OldMag:0.##}/{p.OldDur}s -> {p.Result.Magnitude:0.##}/{p.Result.Duration}s");
            }
            else
            {
                sum.Reported++;
                if (s.VerboseLogging)
                    log.WriteLine($"  note {kind} {Label(rec, winner)}: {p.Info.Name} {p.OldMag:0.##}/{p.OldDur}s: {p.Result.Note}");
            }
        }
        return changed;
    }

    private static void Write(IList<Effect> effects, List<Plan> plans)
    {
        foreach (var p in plans)
        {
            if (p.Result.Outcome != Outcome.Changed) continue;
            var d = effects[p.Index].Data!;
            d.Magnitude = p.Result.Magnitude;
            d.Duration = p.Result.Duration;
        }
    }

    private static string Label(ISkyrimMajorRecordGetter rec, ModKey winner)
    {
        var origin = rec.FormKey.ModKey;
        return $"{rec.EditorID ?? rec.FormKey.ToString()} [{origin}{(winner != origin ? $" via {winner}" : "")}]";
    }
}
