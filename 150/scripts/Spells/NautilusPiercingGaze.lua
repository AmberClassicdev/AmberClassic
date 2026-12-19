-- Nautilus, Titan's Wrath (W), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- A shield of Effect1 + 10 % of Nautilus's maximum health for Effect3 seconds (NautilusPiercingGazeShield). While it holds, his basic
-- attacks set their target and the enemies around it burning for Effect4 + Coefficient * AP magic damage over 2 s (NautilusWDoT).
-- The 10 % of maximum health, the 2 s and the 350-unit splash are from the wiki's description of the release kit (Reconstruction).
SelfExecuteBuildingBlocks = {
  { Function = BBGetPAROrHealth, Params = { DestVar = "MaxHealth", OwnerVar = "Owner", Function = GetMaxHealth, PARType = PAR_MANA } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Base", Effect = 1 } },
  { Function = BBMath, Params = { Src1Var = "MaxHealth", Src1Value = 0, Src2Value = 0.1, DestVar = "Bonus", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "Base", Src2Var = "Bonus", Src1Value = 0, Src2Value = 0, DestVar = "ShieldAbsorb",
      DestVarTable = "NextBuffVars", MathOp = MO_ADD } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", DestVarTable = "NextBuffVars", SrcVar = "Level" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Duration", Effect = 3 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "NautilusPiercingGazeShield",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1,
      Duration = 0, DurationVar = "Duration", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false,
      IsHiddenOnClient = false } },
}
