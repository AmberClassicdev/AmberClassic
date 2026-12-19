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
PreLoadBuildingBlocks = {
  { Function = BBPreloadSpell, Params = { Name = "hecarimwanimation" } },
  { Function = BBPreloadSpell, Params = { Name = "apbonusdamagetotowers" } },
  { Function = BBPreloadSpell, Params = { Name = "championchampiondelta" } },
  { Function = BBPreloadSpell, Params = { Name = "hecarimpassive" } },
}
