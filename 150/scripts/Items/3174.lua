-- NOT RETAIL. Athene's Unholy Grail (1.0.0.150). UNIQUE Passive: 15% Cooldown Reduction. UNIQUE Passive: restores 12% of maximum Mana
-- on a kill or assist. UNIQUE Passive: Mana Regen +1% per 1% Mana missing, not stacking with Chalice of Harmony. Numbers: the item's description in the 1.0.0.150 client text.
-- The regeneration is the 1.0.0.132 ChaliceOfHarmony buff itself (one buff for the two items, so they do not stack); the cooldown
-- reduction is the release's hidden buff ChaliceOfDiscord (Spells/ChaliceOfDiscord.lua). The kill or assist counts champions only, as
-- the 1.0.0.132 takedown items do. The first window opens 9 seconds after the purchase: Riot's 1.0.0.150 replay ef6436cb (Orianna, Cooldown
-- Reduction 4% to 19% at 9.1 s) and the 1.0.0.151 ones (9.1 to 9.4 s).
UpdateSelfBuffActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 9, TrackTimeVar = "LastWindow", TrackTimeVarTable = "InstanceVars", ExecuteImmediately = false }, SubBlocks = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ChaliceOfDiscord", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 10, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ChaliceOfHarmony", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 10, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  } },
}
ItemOnKillBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
    { Function = BBGetPAROrHealth, Params = { DestVar = "MaxMana", OwnerVar = "Owner", Function = GetMaxPAR, PARType = PAR_MANA } },
    { Function = BBMath, Params = { Src1Var = "MaxMana", Src1Value = 0, Src2Value = 0.12, DestVar = "Restore", MathOp = MO_MULTIPLY } },
    { Function = BBIncPAR, Params = { TargetVar = "Owner", Delta = 0, DeltaVar = "Restore", PARType = PAR_MANA } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "athenesunholygrail_manarestore_tar.troy", Flags = 0, EffectIDVar = "Restore", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true } },
  } },
}
ItemOnAssistBuildingBlocks = ItemOnKillBuildingBlocks
