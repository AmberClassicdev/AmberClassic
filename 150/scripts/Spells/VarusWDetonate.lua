-- Varus, Blight: the detonation, on the unit one of his abilities has just hit (see VarusW.lua). NOT RETAIL: written for Amberline
-- (150/scripts/README.md). The 1.0.0.150 stubs of VarusQMissile, VarusEMissile and VarusRMissile all name this script, and its own stub
-- preloads VarusWDetonate1, 2 and 3: one effect per number of stacks. Effect2 + Coefficient2 * AP percent of the unit's maximum health
-- per stack as magic damage, at most 360 against monsters (1.0.0.150 tooltip). The buff does its work as it is added and then runs out.
OnBuffActivateBuildingBlocks = {
  { Function = BBGetBuffCountFromCaster, Params = { DestVar = "Blight", TargetVar = "Owner", CasterVar = "Attacker", BuffName = "VarusWDebuff" } },
  { Function = BBIf, Params = { Src1Var = "Blight", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetSlotSpellInfo, Params = { DestVar = "WLevel", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
          OwnerVar = "Attacker", Function = GetSlotSpellLevel } },
    { Function = BBGetSpellEffect, Params = { DestVar = "PerStack", SpellName = "VarusW", Effect = 2, LevelVar = "WLevel" } },
    { Function = BBGetSpellCoefficient, Params = { DestVar = "PerStackAP", Coefficient = 2, SpellName = "VarusW" } },
    { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Attacker", DestVar = "AP" } },
    { Function = BBMath, Params = { Src1Var = "AP", Src1Value = 0, Src2Var = "PerStackAP", Src2Value = 0, DestVar = "PerStackAP", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "PerStack", Src1Value = 0, Src2Var = "PerStackAP", Src2Value = 0, DestVar = "PerStack", MathOp = MO_ADD } },
    { Function = BBMath, Params = { Src1Var = "PerStack", Src1Value = 0, Src2Var = "Blight", Src2Value = 0, DestVar = "Percent", MathOp = MO_MULTIPLY } },
    { Function = BBGetPAROrHealth, Params = { DestVar = "TargetMaxHealth", OwnerVar = "Owner", Function = GetMaxHealth, PARType = PAR_MANA } },
    { Function = BBMath, Params = { Src1Var = "TargetMaxHealth", Src1Value = 0, Src2Var = "Percent", Src2Value = 0, DestVar = "BlightDamage", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "BlightDamage", Src1Value = 0, Src2Value = 0.01, DestVar = "BlightDamage", MathOp = MO_MULTIPLY } },
    { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TargetTeam" } },
    { Function = BBIf, Params = { Src1Var = "TargetTeam", Value2 = TEAM_NEUTRAL, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBMath, Params = { Src1Var = "BlightDamage", Src1Value = 0, Src2Value = 360, DestVar = "BlightDamage", MathOp = MO_MIN } },
    } },
    { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
    { Function = BBIf, Params = { Src1Var = "Blight", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "VarusWDetonate1.troy", Flags = 0, EffectIDVar = "Fx",
          TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
            FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    } },
    { Function = BBIf, Params = { Src1Var = "Blight", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "VarusWDetonate2.troy", Flags = 0, EffectIDVar = "Fx",
          TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
            FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    } },
    { Function = BBIf, Params = { Src1Var = "Blight", Value2 = 3, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "VarusWDetonate3.troy", Flags = 0, EffectIDVar = "Fx",
          TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
            FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    } },
    { Function = BBSpellBuffRemoveStacks, Params = { TargetVar = "Owner", AttackerVar = "Attacker", BuffName = "VarusWDebuff", NumStacks = 10 } },
    { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Owner", Damage = 0,
        DamageVar = "BlightDamage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_PROC, PercentOfAttack = 1, SpellDamageRatio = 0,
        PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  } },
}
