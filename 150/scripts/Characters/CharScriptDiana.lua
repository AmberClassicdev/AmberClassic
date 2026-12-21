-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Diana, character script. Moonsilver Blade: DianaPassive (+20% attack speed) for good; every third strike that lands cleaves the enemies
-- within 250 of its target for 20-290 by level (+0.6 ability power) magic damage. The 150 data holds none (the tooltip's @f1@ and @f2@
-- are script-computed). The table and the 0.6 are a 2012 guide's (mobafire.com build 236151: "20 / 25 / 30 / 40 / 50 / 65 / 80 / 95 /
-- 110 / 125 / 140 / 155 / 175 / 195 / 215 / 240 / 265 / 290 (+0.6 per ability power)"), which the wiki's patch history confirms: V3.7
-- lowered the table from 20/25/30/40/50/65..., V4.4 raised the ratio to 0.8 from 0.6 (wiki.leagueoflegends.com/en-us/Diana/Patch_history).
-- DianaArcReady shows after the second strike: Riot sent it as an Aura (type 1, 25000 s; 914 adds in the 150/151 replays).
SetVarsByLevelBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "CleaveBase", SrcValueByLevel = { 20, 25, 30, 40, 50, 65, 80, 95, 110, 125, 140, 155, 175, 195, 215, 240, 265, 290 } } },
}
CharOnActivateBuildingBlocks = {
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ChampionChampionDelta", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "APBonusDamageToTowers", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DianaPassive", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Aura, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "Strikes", SrcValue = 0 } },
  -- Riot's replays: Dark Valkyrie Diana's mask, a loop played once, at the start.
  { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "DianaSkin" } },
  { Function = BBIf, Params = { Src1Var = "DianaSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "skin1mask", ScaleTime = 0, TargetVar = "Owner", Loop = true, Blend = false, Lock = false } },
  } },
}
CharOnHitUnitBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Miss, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "Strikes", Src1VarTable = "CharVars", Src1Value = 0, Src2Value = 1, MathOp = MO_ADD, DestVarTable = "CharVars", DestVar = "Strikes" } },
    { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "Strikes", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DianaArcReady", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Aura, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    } },
    { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "Strikes", Value2 = 3, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "Strikes", SrcValue = 0 } },
      { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DianaArcReady", ResetDuration = 0 } },
      { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Owner", DestVar = "AbilityPower" } },
      { Function = BBMath, Params = { Src1Var = "AbilityPower", Src1Value = 0, Src2Value = 0.6, MathOp = MO_MULTIPLY, DestVar = "Bonus" } },
      { Function = BBMath, Params = { Src1Var = "CleaveBase", Src1VarTable = "CharVars", Src1Value = 0, Src2Var = "Bonus", Src2Value = 0, MathOp = MO_ADD, DestVar = "Cleave" } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "diana_passive.troy", BindObjectVar = "Owner", PosVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
      { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Target", Range = 250, Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit" }, SubBlocks = {
        { Function = BBApplyDamage, Params = { TargetVar = "Unit", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 0, DamageVar = "Cleave", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_PROC, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "diana_basicattack_tar.troy", BindObjectVar = "Unit", TargetObjectVar = "Unit", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
      } },
    } },
  } },
}
-- Lunar Rush turns Diana to her target at the cast: Riot sent a FaceDirection (150 0x4D) with every R cast answer (311 of 311, 1.0.0.150/151 replays).
CharOnSpellCastBuildingBlocks = {
  { Function = BBGetCastInfo, Params = { DestVar = "Slot", Info = GetSpellSlot } },
  { Function = BBIf, Params = { Src1Var = "Slot", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
    { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos" } },
  } },
}
PreLoadBuildingBlocks = {
  { Function = BBPreloadSpell, Params = { Name = "dianacombatbuff" } },
  { Function = BBPreloadSpell, Params = { Name = "dianapassive" } },
  { Function = BBPreloadSpell, Params = { Name = "apbonusdamagetotowers" } },
  { Function = BBPreloadSpell, Params = { Name = "championchampiondelta" } },
  { Function = BBPreloadSpell, Params = { Name = "dianashieldbuff" } },
  { Function = BBPreloadSpell, Params = { Name = "dianaorbsbuff" } },
  { Function = BBPreloadSpell, Params = { Name = "dianateleportbuff" } },
}
