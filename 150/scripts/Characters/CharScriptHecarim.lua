-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Hecarim. Warpath: attack damage equal to a share of his bonus movement speed (HecarimPassive). The base speed is the speed he has when
-- the character script starts (no buff, no item). The share is 10/12.5/15/17.5/20/22.5%: the values before V4.13 raised them to
-- 15-27.5% (wiki.leagueoflegends.com/en-us/Hecarim/Patch_history; no earlier change is listed). The tooltip's value (@f2@) is computed by a
-- script the 150 client does not ship. The steps at levels 1/3/6/9/12/15 (one every three levels) are the RiotZed 4.17 kit's
-- (git.riotzed.com/RiotZed/server-public, MIT); the wiki entry does not give the levels.
-- The unit collision part is not written (no native for it in the shipped scripts).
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
