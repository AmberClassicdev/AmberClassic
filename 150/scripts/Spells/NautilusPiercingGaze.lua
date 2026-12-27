-- Nautilus, Titan's Wrath (W), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- A shield of Effect1 + 10 % of Nautilus's bonus health for Effect3 seconds (NautilusPiercingGazeShield). While it holds, his basic
-- attacks set their target and the enemies around it burning for Effect4 + Coefficient * AP magic damage (NautilusWDoT; the tooltip
-- says "over 2 seconds", Riot's traffic shows two halves one second apart, see NautilusPiercingGazeShield.lua).
-- The 10 % of bonus health is the 1.0.0.150 tooltip's. Riot adds the shield buff with the cast answer and a duration of 9.75
-- (25 of 25 casts in the 1.0.0.151 replays, Effect3 = 10): Effect3 less the 0.25 s of the cast. The splash reaches the spell's CastRadius (225) around the target:
-- the data's own radius; LoL Wikia, Nautilus, rev 1443242 (2012-11-02) says "within 175 range of his target" (no source given), and the
-- 350 used before came from a later kit. Bonus health is GetFlatHPPoolMod (items and buffs, not the growth per level).
-- Titan's Wrath resets his attack timer: of the 48 casts Riot's servers took less than 1.2 s after one of his attacks (1.0.0.146, 151 and 152
-- replays; no 1.0.0.150 replay has him and no patch note in between changes it), 43 were followed by the next attack within 0.1 s, with a swing
-- in its windup stopped and begun again; his attacks are otherwise about 1.5 s apart, and none of 101 Riptides did it.
SelfExecuteBuildingBlocks = {
  { Function = BBCancelAutoAttack, Params = { TargetVar = "Owner", Reset = true } },
  { Function = BBGetStat, Params = { Stat = GetFlatHPPoolMod, TargetVar = "Owner", DestVar = "MaxHealth" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Base", Effect = 1 } },
  { Function = BBMath, Params = { Src1Var = "MaxHealth", Src1Value = 0, Src2Value = 0.1, DestVar = "Bonus", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "Base", Src2Var = "Bonus", Src1Value = 0, Src2Value = 0, DestVar = "ShieldAbsorb",
      DestVarTable = "NextBuffVars", MathOp = MO_ADD } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", DestVarTable = "NextBuffVars", SrcVar = "Level" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Duration", Effect = 3 } },
  { Function = BBMath, Params = { Src1Var = "Duration", Src1Value = 0, Src2Value = 0.25, DestVar = "Duration", MathOp = MO_SUBTRACT } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "NautilusPiercingGazeShield",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1,
      Duration = 0, DurationVar = "Duration", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false,
      IsHiddenOnClient = false } },
}
