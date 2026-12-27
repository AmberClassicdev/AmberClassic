-- NOT RETAIL. The Twisted Treeline's own aura (1.0.0.150, LEVELS/Map10): the buff every champion carries on the new Twisted Treeline
-- (BuffName TwistedAura, PersistsThroughDeath, the stub's), the one whose stub preloads the altar tiers (TreelineMasterBuffT0, T1Left,
-- T1Right, T2). The engine adds it to every champion of a Map10 match (TwistedTreelineScript).
-- Its effect is the map's passive mana regeneration: "All champions passively gain up to +150% mana regeneration based upon their
-- percentage of missing mana (e.g. 0% mana -> +150% regeneration, 50% mana -> +75% regeneration, 100% mana -> +0% regeneration)"
-- (LoL wiki, page Twisted Treeline, revision of 6 November 2012). Written as Chalice of Harmony's 1.0.0.132 script writes its own
-- (Spells/ChaliceOfHarmony.luaobj: IncPercentPARRegenMod of the missing mana fraction), at 1.5 times the missing fraction.
-- Reconstruction: that this buff, and not another, carries the regeneration (no 1.0.0.150 file says which script did).
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBGetPAROrHealth, Params = { DestVar = "PercentMana", OwnerVar = "Owner", Function = GetPARPercent, PARType = PAR_MANA } },
  { Function = BBMath, Params = { Src2Var = "PercentMana", Src1Value = 1, Src2Value = 0, DestVar = "PercentMissing", MathOp = MO_SUBTRACT } },
  { Function = BBMath, Params = { Src1Var = "PercentMissing", Src1Value = 0, Src2Value = 1.5, DestVar = "RegenBonus", MathOp = MO_MULTIPLY } },
  { Function = BBIncPercentPARRegenMod, Params = { PARType = PAR_MANA, TargetVar = "Owner", DeltaVar = "RegenBonus", Delta = 0 } },
}
-- A champion that dances carries TTSpiderDanceToken, which this buff's stub preloads, for 5 s: Vilemaw's TTSpiderDanceManager looks for it.
BuffOnEmoteBuildingBlocks = {
  { Function = BBIfEmoteIs, Params = { EmoteId = 0 }, SubBlocks = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "TTSpiderDanceToken", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 5, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = true } },
  } },
}
