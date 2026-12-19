-- NOT RETAIL. Locket of the Iron Solari (1.0.0.150). UNIQUE Aura: nearby allied champions gain 15 Health Regen per 5 seconds. UNIQUE
-- Active: shield the holder and nearby allies for 5 seconds, absorbing 50 (+10 per level) damage (60 second cooldown). Numbers: the item description of patch 1.0.0.150 (wiki item page of that patch).
-- The aura is the release's buff IronStylusAura (Spells/IronStylusAura.lua); its radius, 1200, is the 1.0.0.132 Aegis of the Legion's
-- (3105, the Locket's component), as the 1.0.0.150 description gives none. The active is the record's IronStylus (Spells/IronStylus.lua).
UpdateSelfBuffActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 1, TrackTimeVar = "LastAura", TrackTimeVarTable = "InstanceVars", ExecuteImmediately = true }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
      { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 1200, Flags = "AffectFriends AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "IronStylusAura", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 1.2, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
      } },
    } },
  } },
}
