-- NOT RETAIL. Wish (1.0.0.132 script: Soraka's R). The 132 script draws Wish_tar.troy only on an ally left below full health by the heal.
-- Riot's 1.0.0.151 traffic (150/replays/151, the 1.0.0.150 protocol; no Wish change in the 151 notes) sends it on every living allied champion
-- at each cast (5 per cast in 2027a60c, 4e14c5d9, 5944afbf; fewer only with allies dead), bound to the ally with no target object (target 0).
-- The 150 script is not shipped: the burst moves out of the condition, without its target object; the assist marker keeps the 132 condition.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "Wish_tar.troy" },
    Block = { Function = BBSetVarInTable, Params = { DestVar = "WishFxDrawnAbove", SrcValue = 0 } } },
  { Global = "TargetExecuteBuildingBlocks", Function = "BBIf", Where = { Src1Var = "Temp1" },
    Before = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "Wish_tar.troy", Flags = 0, BindFlexToOwnerPAR = true, EffectIDVar = "Infuse", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true } },
    } },
}
