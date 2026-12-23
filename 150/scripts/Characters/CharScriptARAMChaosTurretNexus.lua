-- NOT RETAIL, Reconstruction (1.0.0.150 ARAM, Proving Grounds): the 1.0.0.150 client ships CharScriptARAMChaosTurretNexus with its preload table only
-- (turretbonushealth, turretchampiondelta, turretassistmanager, turretdamagemanager: no turretbonus). Its blocks are the 1.0.0.132 Summoner's Rift nexus turret's (CharScriptOrderTurretAngel:
-- TurretBonusHealth 125 a champion, BubbleSize 1000, the managers, dodge piercing, 30% armor penetration (Patches/CharScriptOrderTurretNormal.lua)) without the TurretBonus
-- growth, which the 150 preload table leaves out.
CharOnActivateBuildingBlocks = {
  {
    Function = BBSetVarInTable,
    Params = { DestVar = "BonusHealth", DestVarTable = "NextBuffVars", SrcValue = 125 },
  },
  {
    Function = BBSetVarInTable,
    Params = { DestVar = "BubbleSize", DestVarTable = "NextBuffVars", SrcValue = 1000 },
  },
  {
    Function = BBSpellBuffAdd,
    Params = {
      TargetVar = "Owner",
      AttackerVar = "Owner",
      BuffName = "TurretBonusHealth",
      BuffAddType = BUFF_REPLACE_EXISTING,
      BuffType = BUFF_Internal,
      MaxStack = 1,
      NumberOfStacks = 1,
      Duration = 1,
      BuffVarsTable = "NextBuffVars",
      TickRate = 0,
    },
  },
  {
    Function = BBSpellBuffAdd,
    Params = {
      TargetVar = "Owner",
      AttackerVar = "Owner",
      BuffName = "TurretChampionDelta",
      BuffAddType = BUFF_REPLACE_EXISTING,
      BuffType = BUFF_Internal,
      MaxStack = 1,
      NumberOfStacks = 1,
      Duration = 25000,
      BuffVarsTable = "NextBuffVars",
      TickRate = 10,
    },
  },
  {
    Function = BBSpellBuffAdd,
    Params = {
      TargetVar = "Owner",
      AttackerVar = "Owner",
      BuffName = "TurretAssistManager",
      BuffAddType = BUFF_RENEW_EXISTING,
      BuffType = BUFF_Internal,
      MaxStack = 1,
      NumberOfStacks = 1,
      Duration = 25000,
      BuffVarsTable = "NextBuffVars",
      TickRate = 1,
    },
  },
  {
    Function = BBSpellBuffAdd,
    Params = {
      TargetVar = "Owner",
      AttackerVar = "Owner",
      BuffName = "TurretDamageManager",
      BuffAddType = BUFF_RENEW_EXISTING,
      BuffType = BUFF_Internal,
      MaxStack = 1,
      NumberOfStacks = 1,
      Duration = 25000,
      BuffVarsTable = "NextBuffVars",
      TickRate = 1,
    },
  },
  { Function = BBSetDodgePiercing, Params = { TargetVar = "Owner", Value = true } },
}
UpdateSelfBuffStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentArmorPenetrationMod, TargetVar = "Owner", Delta = 0.3 } },
}
PreLoadBuildingBlocks = {
  { Function = BBPreloadSpell, Params = { Name = "turretbonushealth" } },
  { Function = BBPreloadSpell, Params = { Name = "turretchampiondelta" } },
  { Function = BBPreloadSpell, Params = { Name = "turretassistmanager" } },
  { Function = BBPreloadSpell, Params = { Name = "turretdamagemanager" } },
}
