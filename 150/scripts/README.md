# Scripts written for Amberline (1.0.0.150)

NOT RETAIL. The 1.0.0.150 client ships its spell, item and character scripts with their preload tables only, and the champions it adds
(and a few reworked spells) have no shipped script in any release. Their kits are written here by hand, in the building-block vocabulary
the shipped scripts use, and the server reads them in place of the shipped files.

- `Spells/<Name>.lua` stands for `DATA/Spells/<Name>.luaobj` (it enters the merged Spells folder, so the script index lists it).
- `Characters/CharScript<Name>.lua` stands for `DATA/Characters/<any>/Scripts/CharScript<Name>.luaobj`.
- A written script wins over every shipped file of the same name. A written spell keeps the globals of the release's own stub of that
  name (`BuffName`, `SpellToggleSlot`, `AutoBuffActivateEffect`, `NotSingleTargetSpell` ..., read from the player's files when the merged
  folder is built); an assignment in the written file replaces the stub's.

The build copies this folder beside the binaries as `authored-scripts`. `AMBERLINE_AUTHORED_SCRIPTS` points the server at another folder;
a build run from the tree finds this one by walking up from its binaries.

## Form

Data only, read by `LuaTableSource` (host/src/Amberline/Data): global assignments of tables, strings, numbers, booleans, nil and bare names.
A bare name is a reference the engine resolves (a building-block function, a constant such as `MAGIC_DAMAGE`), or the value of a name
assigned earlier in the same file. No functions, no expressions.

```lua
NotSingleTargetSpell = true
SpellDamageRatio = 0.5
TargetExecuteBuildingBlocks = {
  { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", TargetVar = "Target", Damage = 0, DamageVar = "Damage",
      DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0.5 } },
}
```

The check `scripting.authored-scripts-load-and-name-known-functions` loads every file here and fails on a syntax error, a function the
engine does not define or a name it cannot resolve.

## Numbers

No number is copied out of the client's files into a script (CONTRIBUTING.md). A number the spell data holds is read at run time with the
Amberline native `BBGetSpellEffect`: `DestVar` (in `DestVarTable`) = `SpellData*Effect<Effect>Level<level>Amount` of `SpellName` (default: the
running script), at `Level`/`LevelVar` (default: the scope's level; past the last rank reads the last rank; a missing effect reads 0).

```lua
{ Function = BBGetSpellEffect, Params = { DestVar = "BaseDamage", Effect = 1, SpellName = "ZiggsQ" } },
```

With `DataField` (`CastRange`, `CastRadius`, `Coefficient` ...) the native reads that number of the spell's `SpellData` section instead;
`DataFieldByLevel = true` reads the field of the level first (`Cooldown3`), then the plain field.

`BBGetAttackTarget` (`UnitVar`, `DestVar`) gives the live unit that `UnitVar` is ordered to attack, else `Nothing` (Rengar's leap).

A charged spell (Varus's Piercing Arrow) reads the 1.0.0.150 client's charge updates from `CharVars`: `ChargePosition` (the aim, an
x, y, z table), `ChargeSlot`, and `ChargeReleased` (1 once the player lets go; the spell sets it back to 0). The server writes them
(`SpellSystem.UpdateCharge`, from `ChargePackets`).

Any other number (a ratio, a radius, a duration the data does not hold) comes from public sources such as the patch notes, and the
script says which in a comment.

## Patches of shipped scripts

`Patches/<Name>.lua` changes a shipped 1.0.0.132 script that still runs on 150 (`SonaHymnofValor`, `CharScriptSona`) where a later patch note
changes one of its numbers, without writing the script again: the file lists the hook table, the block's function, the parameters that pick
the block and the parameters to set (GameDataPaths.Patches.cs). The server applies it to the player's own file when it reads it; a patch that
does not find the expected number of blocks fails the load. Each file quotes the note it follows. `Block` replaces the matched block,
`Before` puts blocks ahead of it (a value the matched block then reads, such as a number of the player's 150 spell data). The old champions
S to Z have their number changes as rows of `BbScriptOverrides.Line150.StoZ.cs` and the rest here (TwoShivPoison, InfiniteDuress, Infuse,
VladimirTidesofBloodNuke, ToxicShotParticle).
`Remove` takes parameters off the matched blocks, and `Append` (with `Global` only) adds blocks at the end of a hook, which it makes when the
shipped script has none (Jax's stack on a missed attack goes in a `CharOnMiss` that CharScriptJax lacks).

Seven camp monsters (`CharScriptAncientGolem`, `GiantWolf`, `Golem`, `LizardElder`, `SmallGolem`, `Wolf`, `Wraith`) have a patch for another reason:
their 1.0.0.150 records already hold the health, attack damage, gold and experience changes that the 132 character script makes on spawn
(`BBIncPermanent*`), so those deltas are set to 0 instead of being added twice. The LesserWraith record does not hold its -11 experience and keeps
its script as is.

## Items

`Items/<id>.lua` stands for `DATA/Items/<id>.luaobj` the same way (merged Items folder, the release's stub globals first). An item with a
written script runs from it (`BbItemModule.IsConverted`). The ten written so far are the 1.0.0.150 items no release ships a script for:
3084, 3090, 3104, 3122, 3153, 3156, 3159, 3174, 3188, 3190 (Bonetooth Necklace 3166-3171 and Head of Kha'Zix 3175 go with Rengar). Their
buffs carry the names the release's stubs preload (Bloodmail2, Witchcap, Pulverizer, PhaseBladeBuff, ChaliceOfDiscord, KitaesAphoticOrb2,
SwordOfFeastAndFamine, IronStylus ...), and where a 1.0.0.132 buff already does the job (Hexdrinker, GrievousWound, MadredsRazors,
ChaliceOfHarmony, HextechSweeper) the written item adds that buff by name. Checks: `items.authored150.*`.
