-- NOT RETAIL. Lord Van Damm's Pillager (1.0.0.150): UNIQUE Passive +10% Cooldown Reduction, +25 Armor Penetration, +10% Spell Vamp.
-- The record gives the 40 Attack Damage and 350 Health; the unique passives are the release's buff Pulverizer (Spells/Pulverizer.lua). Numbers: the item's description in the 1.0.0.150 client text.
UpdateSelfBuffActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 9, TrackTimeVar = "LastWindow", TrackTimeVarTable = "InstanceVars", ExecuteImmediately = true }, SubBlocks = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "Pulverizer", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 10, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  } },
}
