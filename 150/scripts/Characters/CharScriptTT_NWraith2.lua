-- NOT RETAIL. TT_NWraith2 (the small wraith of the new Twisted Treeline): the 1.0.0.150 character script ships without code, only its preloads, which name
-- GlobalMonsterBuff. Without this script the monster never grew.
-- Rates: measured on Riot's replication in three spectator replays of 1.0.0.151 (0b45a6be, 6204835c, 8c52f4f3); every camp counts its minutes
-- from 101 s, as the Rift's 1.0.0.132 camp scripts do. No 1.0.0.150 replay of this map is known. The V1.0.0.151 notes rebalance the gold and
-- health of these monsters: the records' own bases changed and stay those of 1.0.0.150 here, but whether the health a minute changed too is not
-- proven either way, so healthPerMinute is the 1.0.0.151 reading.
-- upgradeTimer: in the replays the small wraith alone also grows every 60 s while it stands at full health.
CharOnActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "spawnTime", DestVarTable = "NextBuffVars", SrcValue = 101 } },
  { Function = BBSetVarInTable, Params = { DestVar = "healthPerMinute", DestVarTable = "NextBuffVars", SrcValue = 12 } },
  { Function = BBSetVarInTable, Params = { DestVar = "damagePerMinute", DestVarTable = "NextBuffVars", SrcValue = 0.5 } },
  { Function = BBSetVarInTable, Params = { DestVar = "goldPerMinute", DestVarTable = "NextBuffVars", SrcValue = 0.05 } },
  { Function = BBSetVarInTable, Params = { DestVar = "expPerMinute", DestVarTable = "NextBuffVars", SrcValue = 0.424 } },
  { Function = BBSetVarInTable, Params = { DestVar = "upgradeTimer", DestVarTable = "NextBuffVars", SrcValue = true } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "GlobalMonsterBuff", BuffAddType = BUFF_RENEW_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0,
    CanMitigateDuration = false, IsHiddenOnClient = false } },
}
