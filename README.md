# Apothecary Conversion Patcher

It converts other mods' ingredients, potions and poisons to the style of
[Apothecary](https://www.nexusmods.com/skyrimspecialedition/mods/52130) (`Apothecary.esp`, 1.4).

Apothecary changes how some alchemy effects work, but only on its own records. Other mods' items keep vanilla-style
values. They still work: an instant Restore Health 5 still gives 5 at once. So this patcher is a balance pass that makes
them follow Apothecary's rules.

## Requirements

- Skyrim Special Edition with [Synthesis](https://github.com/Mutagen-Modding/Synthesis).
- `Apothecary.esp` active in the load order. The patcher stops with an error without it.
- To build from source: the .NET 10 SDK.

## Installation

- **From GitHub:** in Synthesis, choose _Git Repository_, paste this repository's URL and select the project
  `synthesis-apothecary-patcher/synthesis-apothecary-patcher.csproj`. Or open the `.synth` file in the repository with
  Synthesis.
- **From a local clone:** choose _Local Solution_ and pick `synthesis-apothecary-patcher.sln`.

## Usage

1. Run Synthesis from your mod manager, so it sees the full load order.
2. Turn on _Dry Run_ the first time. The Synthesis console shows the patcher's lines, each starting with
   `[Apothecary]`:
   - first, the settings in use;
   - then one line per changed effect (`POTION Skooma [Skyrim.esm]: Restore Stamina 25/0s -> 5/10s`);
   - a `note` line per reused effect it left alone;
   - a `skip` line per record it skipped on purpose;
   - last, a summary.
3. Turn off _Dry Run_ and run again. The changes go into the Synthesis group's output plugin (normally
   `Synthesis.esp`). That plugin must load after Apothecary and after the mods it patches. Synthesis output normally goes
   at the end of the load order.
4. Run it again after you add, remove or update alchemy mods.

The patcher copies each record from its winning copy and changes only effect magnitudes and durations. Keywords,
names, models and scripts stay as they are.

## What Apothecary does (derived from its records)

The rules come from comparing Apothecary's 115 INGR and 271 ALCH overrides with the vanilla copies.

- **Ingredients use a table:** every effect has one fixed value, whatever the vanilla value was. For example, every
  Restore Health ingredient is 0.96/s for 10 s, and every Paralysis ingredient is level 3.33 for 10 s. Jarrin Root is
  the only exception.
- **Potions use tiers:** vanilla tier _n_ becomes a fixed Apothecary value. Restore Health 25/50/75/100/150 (instant)
  becomes 5/10/15/20/25 per second for 10 s, and the "Ultimate" full heal becomes 30/s. The patcher turns these pairs
  into ladders (piecewise-linear maps) keyed on the vanilla magnitude.
- **Paralysis:** vanilla paralysis has magnitude 0 and only a duration. Apothecary turns it into "targets up to level
  _mag_" (a scripted effect), so a magnitude-0 paralysis paralyzes no one. Vanilla potion durations 3/5/7/10/15 s become
  levels 10/20/30/40/50 for 10 s.
- **Reused effects:** Apothecary gives twelve vanilla effects a new meaning:

  | Vanilla effect       | Apothecary effect     |
  | -------------------- | --------------------- |
  | Fortify Alchemy      | Fortify Sneak Attacks |
  | Fortify Smithing     | Fortify Unarmed       |
  | Fortify Heavy Armor  | Fortify Shouts        |
  | Fortify Light Armor  | Fortify Armor Rating  |
  | Fortify Enchanting   | Fortify Power Attacks |
  | Ravage Stamina       | Calm                  |
  | Slow                 | Burden                |
  | Ravage Health        | Damage Weapon         |
  | Ravage Magicka       | Damage Armor          |
  | Damage Magicka Regen | Silence               |
  | Damage Stamina Regen | Command               |
  | Weakness to Magic    | Reflect Damage        |

  Calm, Command, Silence and Paralysis are level-based script effects in Apothecary.

## What the patcher changes

|                                            | Ingredients                                | Potions, poisons and food                    |
| ------------------------------------------ | ------------------------------------------ | -------------------------------------------- |
| Restore Health/Magicka/Stamina             | Apothecary's value (0.96/s, 10 s)          | Instant → per second for 10 s, on the ladder |
| Damage Health/Magicka/Stamina              | Apothecary's value                         | Instant → poison over 10 s, on the ladder    |
| Paralysis                                  | Level 3.33, 10 s                           | Duration → level, 10 s                       |
| Reused effects (table above)               | Apothecary's value                         | **Not changed**, listed in the log           |
| Fortify, Resist, Weakness, Fear, Frenzy... | Only with _Ingredients: Other Effects Too_ | Not changed                                  |

- **Small values:** a potion value below 1/s keeps its total and gets a shorter duration. For example, Damage Stamina 5
  becomes 1/s for 3 s, because the game shows magnitudes rounded to whole numbers.
- **Food:** food gets the same rules as potions (setting _Convert Food_, on). Apothecary changes no food effects:
  FoodRestoreHealth/Stamina, FoodDamageStaminaRate and the Survival hunger effects are separate effects that it leaves
  vanilla. So only the few foods and drinks that use alchemy effects change, such as instant Restore Stamina drinks.
  Food with reused effects (for example Aged Flin's Command 40) is noted in the log.
- **Never touched:**
  - deleted records;
  - unnamed potions (script helpers; this is a setting);
  - plugins in _Excluded Mods_;
  - every record that `Apothecary.esp` itself contains. If another plugin wins such a record, the log says
    "Apothecary edits it but loses". Fixing that is a compatibility patch's job.
- **Potions left as they are:** potions whose restore effect is already over time, and paralysis potions that already
  have a level, are only noted in the log.

## Settings

- Convert Ingredients (on)
- Ingredients: Other Effects Too (off)
- Convert Potions and Poisons (on)
- Convert Food (on; works only while Convert Potions and Poisons is on)
- Skip Unnamed Potions (on)
- Excluded Mods
- Dry Run (off)
- Verbose Record Logging (on)

## Build and test

```powershell
dotnet build synthesis-apothecary-patcher.sln
dotnet test synthesis-apothecary-patcher.sln
```

The tests check that each ladder gives Apothecary's own pairs back, and they check the skip rules, dry run and
unnamed potions.

## Open questions

- Potions with reused effects (for example Heritage's Fortify Heavy/Light Armor and its "Impure" Weakness to Magic side
  effects) keep the old magnitudes under the new meaning.
- The ingredient Fortify/Resist values are left alone by default.

Both need a design decision before they are converted.

## Project layout

| Path                                          | Contents                                                                     |
| --------------------------------------------- | ---------------------------------------------------------------------------- |
| `synthesis-apothecary-patcher/Program.cs`     | Synthesis entry point: finds Apothecary's records and the winning INGR/ALCH. |
| `synthesis-apothecary-patcher/EffectTable.cs` | Effect FormKeys, ingredient values, potion ladders, reused-effect list.      |
| `synthesis-apothecary-patcher/Converter.cs`   | Rules for each effect, with no Mutagen records (easy to test).               |
| `synthesis-apothecary-patcher/Patcher.cs`     | Skip rules, logging, writing overrides.                                      |
| `synthesis-apothecary-patcher/Settings.cs`    | Synthesis settings.                                                          |
| `synthesis-apothecary-patcher.Tests/`         | MSTest tests.                                                                |

## Credits

- Author: hoskope.
- Apothecary by its author on Nexus Mods (mod 52130). This patcher contains no Apothecary data except the effect values
  and FormKeys listed in `EffectTable.cs`.
- Built with [Mutagen](https://github.com/Mutagen-Modding/Mutagen) and
  [Synthesis](https://github.com/Mutagen-Modding/Synthesis).

