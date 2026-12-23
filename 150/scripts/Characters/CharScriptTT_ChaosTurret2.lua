-- NOT RETAIL, Reconstruction (1.0.0.150 Twisted Treeline, Map10): the 1.0.0.150 client ships CharScriptTT_ChaosTurret2 with its preload table only
-- (turretprebonus, turretbonushealth, turretchampiondelta, turretassistmanager, turretdamagemanager), and no 1.0.0.132 script has this name, so the turret ran with no script at all
-- (no stealth-revealing bubble, no armor penetration, no damage ramp on champions, no bonus health per enemy champion).
-- CreateLevelProps gives this character to the outer lane turrets (Turret_T1_L_02, T1_R_02, T2_L_02, T2_R_02).
-- Its blocks are those of the 1.0.0.132 Summoner's Rift lane turret with the same preload table, the inner one (CharScriptChaosTurretWorm2): Turret Idle
-- (TurretPreBonus) for 420 s, then the TurretBonus growth for 660.1 s, TurretBonusHealth 250 a champion with an 800 stealth-revealing bubble,
-- the champion delta, assist and damage managers, dodge piercing and 30% armor penetration (Patches/CharScriptOrderTurretNormal.lua). The Rift's outer turret has no Turret Idle
-- phase (it preloads turretbonus), so its timings do not fit this table. No 1.0.0.150 file gives Map10's own figures.
CharOnActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "StartDecay", DestVarTable = "NextBuffVars", SrcValue = 660.1 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "TurretPreBonus", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 420, BuffVarsTable = "NextBuffVars", TickRate = 420 } },
  { Function = BBSetVarInTable, Params = { DestVar = "BonusHealth", DestVarTable = "NextBuffVars", SrcValue = 250 } },
  { Function = BBSetVarInTable, Params = { DestVar = "BubbleSize", DestVarTable = "NextBuffVars", SrcValue = 800 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "TurretBonusHealth", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0.01, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "TurretChampionDelta", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 10 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "TurretAssistManager", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 1 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "TurretDamageManager", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 1 } },
  { Function = BBSetDodgePiercing, Params = { TargetVar = "Owner", Value = true } },
}
UpdateSelfBuffStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentArmorPenetrationMod, TargetVar = "Owner", Delta = 0.3 } },
}
PreLoadBuildingBlocks = {
  { Function = BBPreloadSpell, Params = { Name = "turretprebonus" } },
  { Function = BBPreloadSpell, Params = { Name = "turretbonushealth" } },
  { Function = BBPreloadSpell, Params = { Name = "turretchampiondelta" } },
  { Function = BBPreloadSpell, Params = { Name = "turretassistmanager" } },
  { Function = BBPreloadSpell, Params = { Name = "turretdamagemanager" } },
}
