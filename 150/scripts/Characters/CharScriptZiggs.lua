-- Ziggs, as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Short Fuse: every 12 s (ZiggsPassiveAttack's Effect1) Ziggs's next basic attack deals bonus magic damage (ZiggsShortFuse,
-- ZiggsPassiveAttack); each spell he casts takes 4 s off the wait (patch notes; 4 s until V6.9). The tower bonus came in V1.0.0.151 and is
-- not here.
CharOnActivateBuildingBlocks = {
  -- Riot's 151 server: ZiggsPassiveBuff first, then ZiggsShortFuse, at the spawn (ZiggsPassiveBuff.lua).
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ZiggsPassiveBuff", BuffAddType = BUFF_RENEW_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ZiggsShortFuse", BuffAddType = BUFF_RENEW_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ChampionChampionDelta",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1,
      Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
}
CharOnSpellCastBuildingBlocks = {
  { Function = BBGetCastInfo, Params = { DestVar = "Slot", Info = GetSpellSlot } },
  { Function = BBIf, Params = { Src1Var = "Slot", Value2 = 4, CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "DoesntTriggerSpellCasts", Src1VarTable = "SpellVars", Value2 = true, CompareOp = CO_NOT_EQUAL },
      SubBlocks = {
      { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "ZiggsShortFuseCooldown" }, SubBlocks = {
        { Function = BBGetBuffRemainingDuration, Params = { TargetVar = "Owner", BuffName = "ZiggsShortFuseCooldown", DestVar = "Left" } },
        { Function = BBMath, Params = { Src1Var = "Left", Src1Value = 0, Src2Value = 4, DestVar = "Left", MathOp = MO_SUBTRACT } },
        -- A reset of 0 or less ends the cooldown, whose end gives the fuse back.
        { Function = BBSpellBuffRenew, Params = { TargetVar = "Owner", BuffName = "ZiggsShortFuseCooldown", ResetDuration = 0,
            ResetDurationVar = "Left" } },
      } },
    } },
  } },
}
