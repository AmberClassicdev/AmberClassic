-- NOT RETAIL, Reconstruction (1.0.0.150 ARAM, Proving Grounds): the 1.0.0.150 client ships CharScriptARAMOrderTurretFront with its preload table only
-- (turretbonushealth, turretchampiondelta, turretassistmanager, turretdamagemanager: no turretbonus). Its blocks are the 1.0.0.132 Summoner's Rift lane turret's (CharScriptOrderTurretNormal:
-- TurretBonusHealth 250 a champion, BubbleSize 800, the champion delta, assist and damage managers, dodge piercing, 30% armor penetration (Patches/CharScriptOrderTurretNormal.lua))
-- without the TurretBonus growth, which the 150 preload table leaves out.
UpdateSelfBuffStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentArmorPenetrationMod, TargetVar = "Owner", Delta = 0.3 } },
}
CharOnActivateBuildingBlocks = {
  {
    Function = BBSetVarInTable,
    Params = { DestVar = "BonusHealth", DestVarTable = "NextBuffVars", SrcValue = 250 },
  },
  {
    Function = BBSetVarInTable,
    Params = { DestVar = "BubbleSize", DestVarTable = "NextBuffVars", SrcValue = 800 },
  },
  {
    Function = BBSpellBuffAdd,
    Params = {
      TargetVar = "Owner",
      AttackerVar = "Owner",
      BuffName = "TurretBonusHealth",
      BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true,
      BuffType = BUFF_Internal,
      MaxStack = 1,
      NumberOfStacks = 1,
      Duration = 1,
      BuffVarsTable = "NextBuffVars",
      TickRate = 0,
      CanMitigateDuration = false,
      IsHiddenOnClient = false,
    },
  },
  {
    Function = BBSpellBuffAdd,
    Params = {
      TargetVar = "Owner",
      AttackerVar = "Owner",
      BuffName = "TurretChampionDelta",
      BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true,
      BuffType = BUFF_Internal,
      MaxStack = 1,
      NumberOfStacks = 1,
      Duration = 25000,
      BuffVarsTable = "NextBuffVars",
      TickRate = 10,
      CanMitigateDuration = false,
      IsHiddenOnClient = false,
    },
  },
  {
    Function = BBSpellBuffAdd,
    Params = {
      TargetVar = "Owner",
      AttackerVar = "Owner",
      BuffName = "TurretAssistManager",
      BuffAddType = BUFF_RENEW_EXISTING,
      StacksExclusive = true,
      BuffType = BUFF_Internal,
      MaxStack = 1,
      NumberOfStacks = 1,
      Duration = 25000,
      BuffVarsTable = "NextBuffVars",
      TickRate = 1,
      CanMitigateDuration = false,
      IsHiddenOnClient = false,
    },
  },
  {
    Function = BBSpellBuffAdd,
    Params = {
      TargetVar = "Owner",
      AttackerVar = "Owner",
      BuffName = "TurretDamageManager",
      BuffAddType = BUFF_RENEW_EXISTING,
      StacksExclusive = true,
      BuffType = BUFF_Internal,
      MaxStack = 1,
      NumberOfStacks = 1,
      Duration = 25000,
      BuffVarsTable = "NextBuffVars",
      TickRate = 1,
      CanMitigateDuration = false,
      IsHiddenOnClient = false,
    },
  },
  { Function = BBSetDodgePiercing, Params = { TargetVar = "Owner", Value = true } },
}
PreLoadBuildingBlocks = {
  { Function = BBPreloadSpell, Params = { Name = "turretbonushealth" } },
  { Function = BBPreloadSpell, Params = { Name = "turretchampiondelta" } },
  { Function = BBPreloadSpell, Params = { Name = "turretassistmanager" } },
  { Function = BBPreloadSpell, Params = { Name = "turretdamagemanager" } },
}
