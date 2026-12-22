-- Rengar, Savagery (Q), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- 1.0.0.150 tooltip: "The next basic attack within 6 seconds deals Effect1 (+total attack damage) physical damage. Grants Effect5 % Attack
-- Speed for 3 seconds. Ferocity bonus: additionally deals Effect2 % of Rengar's Attack Damage in bonus damage, and the Attack Speed bonus is
-- doubled." So the attack carries Effect1 more damage, and Effect2 % of his attack damage more when empowered. The hit gives a Ferocity.
-- The buff RengarQBuff shows the client's own ready effects on his weapon and claw (the stub's AutoBuffActivateEffect) for 5 s; the attack
-- itself waits in RengarQBuffBonusInternal (RengarQBuffBonusMAXInternal with Ferocity), 6 s. Both buffs, their durations and their names
-- follow Riot's server (1.0.0.151 spectator replays, 588 casts: RengarQBuff 5 s and the Internal buff 6 s at the cast; the hit removes the
-- Internal buff and adds RengarQBuffBonus, or RengarQBuffBonusMAX, 3 s; the Internal buffs always carry the hidden byte). The 151 notes
-- list no Rengar change.
-- Savagery resets his attack timer: Riot's server (1.0.0.151 spectator replays, 887 casts) followed 703 casts with an attack within 0.1 s,
-- 488 of them with his previous attack under 0.8 s earlier; Wild Cry (W) 12 %, Bola Strike (E) none (Discord report of 21 December 2026:
-- "Q doesnt AA reset"). As Darius' Crippling Strike (DariusNoxianTacticsONH.lua), the cast stops the swing and makes the next one available.
SelfExecuteBuildingBlocks = {
  { Function = BBCancelAutoAttack, Params = { TargetVar = "Owner", Reset = true } },
  -- Empowered cast: each basic ability gets back what was left of its cooldown (CharScriptRengar.lua, RengarManager.lua).
  { Function = BBIf, Params = { Src1Var = "RestoreBasic", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "RestoreBasic", DestVarTable = "CharVars", SrcValue = 0 } },
    { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
    { Function = BBMath, Params = { Src1Var = "BasicReady0", Src1VarTable = "CharVars", Src2Var = "Now", Src1Value = 0, Src2Value = 0, DestVar = "Left",
        MathOp = MO_SUBTRACT } },
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SrcVar = "Left", SlotNumber = 0, SlotType = SpellSlots,
        SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = false } },
    { Function = BBMath, Params = { Src1Var = "BasicReady1", Src1VarTable = "CharVars", Src2Var = "Now", Src1Value = 0, Src2Value = 0, DestVar = "Left",
        MathOp = MO_SUBTRACT } },
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SrcVar = "Left", SlotNumber = 1, SlotType = SpellSlots,
        SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = false } },
    { Function = BBMath, Params = { Src1Var = "BasicReady2", Src1VarTable = "CharVars", Src2Var = "Now", Src1Value = 0, Src2Value = 0, DestVar = "Left",
        MathOp = MO_SUBTRACT } },
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SrcVar = "Left", SlotNumber = 2, SlotType = SpellSlots,
        SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = false } },
  } },
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", DestVarTable = "NextBuffVars", SrcVar = "Level" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Empowered", DestVarTable = "NextBuffVars", SrcVar = "Empowered", SrcVarTable = "CharVars" } },
  { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarQBuffBonusInternal" } },
  { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarQBuffBonusMAXInternal" } },
  { Function = BBIf, Params = { Src1Var = "Empowered", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarQBuffBonusMAXInternal", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 6, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarQBuffBonusInternal", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 6, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
  } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "RengarQBuff", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 5, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  -- The plain cast's cooldown runs from the hit or the end of the buff (RengarQBuff.lua).
  { Function = BBIf, Params = { Src1Var = "Empowered", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SlotNumber = 0, SlotType = SpellSlots, SpellbookType = SPELLBOOK_CHAMPION,
        OwnerVar = "Owner", BroadcastEvent = false } },
  } },
  { Function = BBSetVarInTable, Params = { DestVar = "Empowered", DestVarTable = "CharVars", SrcValue = 0 } },
}
