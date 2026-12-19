-- Rengar, Savagery (Q), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- 1.0.0.150 tooltip: "The next basic attack within 6 seconds deals Effect1 (+total attack damage) physical damage. Grants Effect5 % Attack
-- Speed for 3 seconds. Ferocity bonus: additionally deals Effect2 % of Rengar's Attack Damage in bonus damage, and the Attack Speed bonus is
-- doubled." So the attack carries Effect1 more damage, and Effect2 % of his attack damage more when empowered. The hit gives a Ferocity.
-- The buff RengarQBuff shows the client's own ready effects on his weapon and claw (the stub's AutoBuffActivateEffect).
SelfExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", DestVarTable = "NextBuffVars", SrcVar = "Level" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Empowered", DestVarTable = "NextBuffVars", SrcVar = "Empowered", SrcVarTable = "CharVars" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarQBuff", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 6, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSetVarInTable, Params = { DestVar = "Empowered", DestVarTable = "CharVars", SrcValue = 0 } },
}
