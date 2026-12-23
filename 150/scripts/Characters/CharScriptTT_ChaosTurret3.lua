-- NOT RETAIL, Reconstruction (1.0.0.150 Twisted Treeline, Map10): the 1.0.0.150 client ships CharScriptTT_ChaosTurret3 with its preload table only
-- (turretprebonus, turretbonushealth, turretchampiondelta, turretassistmanager, turretdamagemanager), and no 1.0.0.132 script has this name, so the turret ran with no script at all
-- (no stealth-revealing bubble, no armor penetration, no damage ramp on champions, no bonus health per enemy champion).
-- CreateLevelProps gives this character to the nexus turret (Turret_T1_C_01 / Turret_T2_C_01).
-- Its blocks are the 1.0.0.132 Summoner's Rift nexus turret's (CharScriptChaosTurretNormal): TurretBonusHealth 125 a champion with a 1000 stealth-revealing
-- bubble, the champion delta, assist and damage managers, dodge piercing and 30% armor penetration (Patches/CharScriptOrderTurretNormal.lua). That script starts the TurretBonus growth
-- at once; this preload table names turretprebonus instead, and no file gives the length of that phase for a nexus turret. Choice: the
-- timings of the inhibitor turrets in front of it (Turret Idle 960 s, then TurretBonus for 1200.1 s), which have the same preload table.
CharOnActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "StartDecay", DestVarTable = "NextBuffVars", SrcValue = 1200.1 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "TurretPreBonus", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 960, BuffVarsTable = "NextBuffVars", TickRate = 960 } },
  { Function = BBSetVarInTable, Params = { DestVar = "BonusHealth", DestVarTable = "NextBuffVars", SrcValue = 125 } },
  { Function = BBSetVarInTable, Params = { DestVar = "BubbleSize", DestVarTable = "NextBuffVars", SrcValue = 1000 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "TurretBonusHealth", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 1, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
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
