-- NOT RETAIL. Locket of the Iron Solari (1.0.0.150). UNIQUE Aura: nearby allied champions gain 15 Health Regen per 5 seconds. UNIQUE
-- Active: shield the holder and nearby allies for 5 seconds, absorbing 50 (+10 per level) damage (60 second cooldown). Numbers: the item's description in the 1.0.0.150 client text.
-- The aura is the release's buff IronStylusAura (Spells/IronStylusAura.lua) on the allies and IronStylusParticle on the holder, the
-- way Aegis of the Legion's 1.0.0.132 script splits AuraFriend and AuraSelf (Riot's replays, 151: Particle on the holder, Aura on the others); its radius, 1200, is the 1.0.0.132 Aegis of the Legion's
-- (3105, the Locket's component), as the 1.0.0.150 description gives none. The active is the record's IronStylus (Spells/IronStylus.lua).
-- The first scan comes one second after the purchase, as with the 1.0.0.132 aura items (Riot's 1.0.0.151 replay 066b4dba: the regeneration at 1.4 s).
UpdateSelfBuffActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 1, TrackTimeVar = "LastAura", TrackTimeVarTable = "InstanceVars", ExecuteImmediately = false }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
      { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Owner", Range = 1200, Flags = "AffectFriends AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Unit", Src2Var = "Owner", CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "IronStylusParticle", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 1.2, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = {
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "IronStylusAura", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 1.2, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
        } },
      } },
    } },
  } },
}
