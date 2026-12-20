-- NOT RETAIL. Blade of the Ruined King's heal (1.0.0.150): the missile SwordOfFeastAndFamine fires from the drained champion back to the
-- wielder heals it, on landing, for the active's damage (CharVars.FeastHeal; the item's description in the 1.0.0.150 client text: "healing
-- you for the same amount"). VampHeal.troy is the effect the release's stub preloads and the one Riot's replays (151) show on the wielder
-- when the missile lands. Reconstruction: that the heal itself waits for the missile is read from that effect's timing, not seen in the replays.
TargetExecuteBuildingBlocks = {
  { Function = BBIncHealth, Params = { TargetVar = "Owner", HealerVar = "Owner", Delta = 0, DeltaVar = "FeastHeal", DeltaVarTable = "CharVars" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "VampHeal.troy", Flags = 0, EffectIDVar = "Heal", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
}
