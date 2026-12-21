-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Hecarim. Warpath: attack damage equal to a share of his bonus movement speed (HecarimPassive). The base speed is the speed he has when
-- the character script starts (no buff, no item). The share is 10/12.5/15/17.5/20/22.5/25% at levels 1/3/6/9/12/15/18: the League of
-- Legends wiki's Hecarim page as it stood on 22 October 2012 (WikiTeam's full-history dump of leagueoflegends.wikia.com, archive.org item
-- wiki-leagueoflegendswikiacom); V4.13 later raised it. The tooltip's value (@f2@) is computed by a script the 150 client does not ship.
-- He ignores unit collision (SetGhosted, held by HecarimPassive's stats hook).
CharOnActivateBuildingBlocks = {
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ChampionChampionDelta", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "APBonusDamageToTowers", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBGetStat, Params = { Stat = GetMovementSpeed, TargetVar = "Owner", DestVar = "BaseSpeed" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "BaseSpeed", SrcVar = "BaseSpeed" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "HecarimPassive", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Aura, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
}
-- The spell tooltips' script-computed values: Rampage "(+@f1@)" = 0.6 bonus attack damage, Devastating Charge "(+@f1@)" to "(+@f2@)" = 0.5
-- to 1.0 bonus attack damage, the ratios HecarimRapidSlash and HecarimRampSpeed deal. Riot's 1.0.0.151 traffic (replay 462aa71d1f, Hecarim
-- 0x4000001c, 200 ToolTipVars entries per slot) sets Q (0.6, 1.0 x bonus AD), E (0.5, 1.0 x) and R (1.0 x, which the 150 R tooltip does not
-- show) the same way.
UpdateSelfBuffActionsBuildingBlocks = {
  { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "BonusAD" } },
  { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Value = 0.6, MathOp = MO_MULTIPLY, DestVar = "RampageBonus" } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "RampageBonus", Index = 1, SlotNumber = 0, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "BonusAD", Index = 2, SlotNumber = 0, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Value = 0.5, MathOp = MO_MULTIPLY, DestVar = "ChargeLow" } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "ChargeLow", Index = 1, SlotNumber = 2, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "BonusAD", Index = 2, SlotNumber = 2, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "BonusAD", Index = 1, SlotNumber = 3, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
}
PreLoadBuildingBlocks = {
  { Function = BBPreloadSpell, Params = { Name = "hecarimwanimation" } },
  { Function = BBPreloadSpell, Params = { Name = "apbonusdamagetotowers" } },
  { Function = BBPreloadSpell, Params = { Name = "championchampiondelta" } },
  { Function = BBPreloadSpell, Params = { Name = "hecarimpassive" } },
}
