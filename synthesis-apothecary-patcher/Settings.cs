using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Synthesis.Settings;

namespace SynthesisApothecaryPatcher;

// Author: hoskope

public sealed class Settings
{
    [SynthesisSettingName("Convert Ingredients")]
    [SynthesisTooltip("Give other mods' ingredients Apothecary's fixed value per effect for Restore, Damage, Paralysis and the effects Apothecary reuses (Calm, Command, Silence...).")]
    public bool ConvertIngredients { get; set; } = true;

    [SynthesisSettingName("Ingredients: Other Effects Too")]
    [SynthesisTooltip("Also apply Apothecary's values to Fortify, Resist, Weakness, Fear, Frenzy and the other ingredient effects whose mechanics did not change.")]
    public bool IngredientOtherEffects { get; set; }

    [SynthesisSettingName("Convert Potions and Poisons")]
    [SynthesisTooltip("Instant Restore/Damage Health, Magicka and Stamina become per-second effects on Apothecary's ladder; duration-only Paralysis gets a level.")]
    public bool ConvertPotions { get; set; } = true;

    [SynthesisSettingName("Convert Food")]
    [SynthesisTooltip("Apply the potion rules to food too. Only food that uses alchemy effects changes (instant Restore Stamina drinks and the like); the Food* and Survival effects are not Apothecary's and stay as they are.")]
    public bool ConvertFood { get; set; } = true;

    [SynthesisSettingName("Skip Unnamed Potions")]
    [SynthesisTooltip("Potions without a name are usually script helpers (markers, dummies), not items the player drinks.")]
    public bool SkipUnnamedPotions { get; set; } = true;

    [SynthesisSettingName("Excluded Mods")]
    [SynthesisTooltip("Records that come from, or are won by, one of these plugins are left alone.")]
    public List<ModKey> ExcludedMods { get; set; } = new();

    [SynthesisSettingName("Dry Run")]
    [SynthesisTooltip("Report the planned changes without writing any record.")]
    public bool DryRun { get; set; }

    [SynthesisSettingName("Verbose Record Logging")]
    [SynthesisTooltip("One line per changed or reported effect.")]
    public bool VerboseLogging { get; set; } = true;
}
