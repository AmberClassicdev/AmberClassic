-- NOT RETAIL. Evelynn, 1.0.0.150 (kit remade in 1.0.0.143). The 150 client ships her character script with preloads only. She carries
-- EvelynnPassive (Shadow Walk, the stealth, and the Dark Frenzy cooldown reset), plus the two internal buffs every 1.0.0.132 champion script
-- adds. The 1.0.0.132 SilentKiller buff is gone in 150 (the 150 file no longer preloads it).
CharOnActivateBuildingBlocks = {
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "EvelynnPassive", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "APBonusDamageToTowers", BuffAddType = BUFF_RENEW_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ChampionChampionDelta", BuffAddType = BUFF_RENEW_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
}
CharOnDisconnectBuildingBlocks = {
  {Function = BBSpellCast, Params = {CasterVar = "Owner", TargetVar = "Owner", PosVar = "Owner", EndPosVar = "Owner", OverrideCastPosition = false,
    SlotNumber = 6, SlotType = InventorySlots, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = false,
    UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false}},
}
-- Hate Spike and Ravage tooltips (the 150 client fills "(+@f1@)" from the script; Riot's 1.0.0.151 replays carry 0.4 x bonus attack damage in
-- both, and the wiki of 11/11/2012 gives "+40% bonus AD" for both). Without these writes the client shows 0.
UpdateSelfBuffActionsBuildingBlocks = {
  { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "BonusAD" } },
  { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Value = 0.4, MathOp = MO_MULTIPLY, DestVar = "EvelynnBonus" } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "EvelynnBonus", Index = 1, SlotNumber = 0, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "EvelynnBonus", Index = 1, SlotNumber = 2, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
}
