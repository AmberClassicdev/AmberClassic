-- NOT RETAIL. To the Skies!, 1.0.0.150 (Jayce released in 1.0.0.140). The globals are the 150 file's. Jayce leaps to the target enemy
-- (BBMoveToUnit, stopping 50 short, at 1600: the RiotZed public source's numbers, from 4.17) and, as he lands, every enemy within
-- JayceToTheSkies' secondary cast radius takes Effect1 (+ Coefficient x bonus attack damage) physical damage and is slowed by Effect3
-- percent for Effect5 seconds (150 tooltip; JayceSlow). The landing is the BuffOnMoveEnd of the buff JayceToTheSkiesLock on Jayce.
TargetExecuteBuildingBlocks = {
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "Level", DestVarTable = "NextBuffVars", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION,
    SlotType = SpellSlots, OwnerVar = "Owner", Function = GetSlotSpellLevel}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "JayceToTheSkiesLock", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 2, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true}},
  {Function = BBMoveToUnit, Params = {UnitVar = "Owner", TargetVar = "Target", Speed = 1600, Gravity = 0, MovementOrdersType = CANCEL_ORDER,
    MoveBackBy = 50, MaxTrackDistance = 2000, IdealDistance = 0, TimeOverride = 0}},
}
