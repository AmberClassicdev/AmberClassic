-- NOT RETAIL, Reconstruction (1.0.0.150 ARAM, Proving Grounds): the 1.0.0.150 client ships CharScriptARAMChaosTurretShrine with its preload table only
-- (turretbonus, turretbonushealth: the Summoner's Rift fountain turret's). Its blocks are the 1.0.0.132 CharScriptChaosTurretShrine's
-- (TurretBonus aura for 25000 s, TurretBonusHealth with no bonus health and a 1600 true-sight bubble).
CharOnActivateBuildingBlocks = {
  {
    Function = BBSpellBuffAdd,
    Params = {
      TargetVar = "Owner",
      AttackerVar = "Owner",
      BuffName = "TurretBonus",
      BuffAddType = BUFF_RENEW_EXISTING,
      BuffType = BUFF_Aura,
      MaxStack = 1,
      NumberOfStacks = 1,
      Duration = 25000,
      BuffVarsTable = "NextBuffVars",
      TickRate = 60,
    },
  },
  {
    Function = BBSetVarInTable,
    Params = { DestVar = "BonusHealth", DestVarTable = "NextBuffVars", SrcValue = 0 },
  },
  {
    Function = BBSetVarInTable,
    Params = { DestVar = "BubbleSize", DestVarTable = "NextBuffVars", SrcValue = 1600 },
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
}
PreLoadBuildingBlocks = {
  { Function = BBPreloadSpell, Params = { Name = "turretbonus" } },
  { Function = BBPreloadSpell, Params = { Name = "turretbonushealth" } },
}
