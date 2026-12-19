-- Rengar, Savagery (Q), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- His next attack within 3 s deals Effect1 + Effect2 % of his attack damage more physical damage, and he gains Effect3 % attack speed for 3 s
-- after it. Empowered (five Ferocity): 200 % of his attack damage (V1.0.0.150 notes) and twice the attack speed. The hit gives a Ferocity.
-- Reconstruction (a guide of October 2012): the 3 s windows and the doubled speed.
SelfExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", DestVarTable = "NextBuffVars", SrcVar = "Level" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Empowered", DestVarTable = "NextBuffVars", SrcVar = "Empowered", SrcVarTable = "CharVars" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarQBuff", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 3, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSetVarInTable, Params = { DestVar = "Empowered", DestVarTable = "CharVars", SrcValue = 0 } },
}
