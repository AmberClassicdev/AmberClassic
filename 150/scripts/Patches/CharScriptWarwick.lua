-- NOT RETAIL. CharScriptWarwick (1.0.0.132 script) with Eternal Thirst at 1.0.0.150:
--   1.0.0.134 (Warwick's patch history on the League of Legends wiki): "Adds 3-16 magic damage per stack and restores 3-16 health per stack";
--   the amounts by level are those of Warwick's wiki page of 5 November 2012: 3 / 3.5 / 4 / 4.5 / 5 / 5.5 / 6 / 6.5 at levels 1-8, then
--   7 to 16 at levels 9-18 (the 1.0.0.132 script heals 6 / 12 / 18 per stack by six levels and deals no damage);
--   1.0.0.146: "A buff icon was added": the stacks on the struck unit are the 150 client's EternalThirstBuff (its stub carries the Eternal Thirst
--   icon, and its tooltip game_buff_tooltip_EternalThirstBuff, "Warwick has spilled this unit's blood", describes the struck unit), shown as a
--   debuff, where the 1.0.0.132 script stacked an internal EternalThirst. Riot's BuffAdd2 of EternalThirstBuff carries BUFF_CombatEnchancer, 2,
--   not hidden (150/151 replays, 731 adds), so the client draws it with the buff colour, not the debuff one.
-- Each landed attack on a unit other than a turret stacks the buff (3 at most, 4.1 s), then deals the amount per stack times the stacks as magic
-- damage to that unit and heals Warwick for the same.
Patches = {
  { Global = "SetVarsByLevelBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "LifeStealAmount" },
    Set = { SrcValueByLevel = { 3, 3.5, 4, 4.5, 5, 5.5, 6, 6.5, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 } } },
  { Global = "CharOnHitUnitBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "EternalThirst" },
    Set = { BuffName = "EternalThirstBuff", BuffType = BUFF_CombatEnchancer } },
  { Global = "CharOnHitUnitBuildingBlocks", Function = "BBGetBuffCountFromAll", Where = { BuffName = "EternalThirst" },
    Set = { BuffName = "EternalThirstBuff" } },
  { Global = "CharOnHitUnitBuildingBlocks", Function = "BBIncHealth", Where = { DeltaVar = "LifeStealToHeal" },
    Before = {
      { Function = BBApplyDamage, Params = { AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Target", Damage = 0, DamageVar = "LifeStealToHeal",
        DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_PROC, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0,
        IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    } },
}
