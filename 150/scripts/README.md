# Scripts written for Amberline (1.0.0.150)

NOT RETAIL. The 1.0.0.150 client ships its spell, item and character scripts with their preload tables only, and the champions it adds
(and a few reworked spells) have no shipped script in any release. Their kits are written here by hand, in the building-block vocabulary
the shipped scripts use, and the server reads them in place of the shipped files.

- `Spells/<Name>.lua` stands for `DATA/Spells/<Name>.luaobj` (it enters the merged Spells folder, so the script index lists it).
- `Characters/CharScript<Name>.lua` stands for `DATA/Characters/<any>/Scripts/CharScript<Name>.luaobj`.
- A written script wins over every shipped file of the same name.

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

Numbers come from the 1.0.0.150 inibin files where the script reads them there (`SrcValueByLevel`, `EffectAmount` ...); a number written
in a script says where it comes from.
