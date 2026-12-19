-- NOT RETAIL. Transform: Mercury Cannon's charge, 1.0.0.150. As a buff: the first cannon hit after the transform lowers the target's armor and
-- magic resist by JayceStanceHtG Effect2 percent for Effect3 seconds at Jayce's Transform rank (JaycePassiveDebuff; 150 tooltip), then
-- the charge ends. The same file is the charged attack's spell (ExtraSpell4), which CharScriptJayce makes his attack while the buff lasts.
BuffOnHitUnitBuildingBlocks = {
  {Function = BBSpellBuffRemoveCurrent, Params = {TargetVar = "Owner"}},
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "RLevel", SpellSlotValue = 3, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
    OwnerVar = "Owner", Function = GetSlotSpellLevel}},
  {Function = BBGetSpellEffect, Params = {DestVar = "Shred", Effect = 2, SpellName = "JayceStanceHtG", LevelVar = "RLevel"}},
  {Function = BBMath, Params = {Src1Var = "Shred", Src1Value = 0, Src2Value = -100, DestVar = "Shred", DestVarTable = "NextBuffVars", MathOp = MO_DIVIDE}},
  {Function = BBGetSpellEffect, Params = {DestVar = "ShredTime", Effect = 3, SpellName = "JayceStanceHtG", LevelVar = "RLevel"}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Target", AttackerVar = "Owner", BuffName = "JaycePassiveDebuff", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Shred, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "ShredTime",
    BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
}
