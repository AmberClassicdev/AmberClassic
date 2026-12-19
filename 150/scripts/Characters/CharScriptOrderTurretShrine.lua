-- NOT RETAIL, Reconstruction: the 1.0.0.132 game has no CharScriptOrderTurretShrine, so the Order fountain turret ran without a script
-- (no stealth-revealing bubble), while the Chaos one had its own. The 1.0.0.150 client ships CharScriptOrderTurretShrine with a preload
-- table (turretbonus, turretbonushealth), the same as CharScriptChaosTurretShrine's. Its blocks are the 1.0.0.132
-- CharScriptChaosTurretShrine's (TurretBonus aura for 25000 s, TurretBonusHealth with no bonus health and a 1600 stealth-revealing bubble).
CharOnActivateBuildingBlocks = {
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "TurretBonus", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 60 } },
  { Function = BBSetVarInTable, Params = { DestVar = "BonusHealth", DestVarTable = "NextBuffVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "BubbleSize", DestVarTable = "NextBuffVars", SrcValue = 1600 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "TurretBonusHealth", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 1, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
}
PreLoadBuildingBlocks = {
  { Function = BBPreloadSpell, Params = { Name = "turretbonus" } },
  { Function = BBPreloadSpell, Params = { Name = "turretbonushealth" } },
}
