-- NOT RETAIL. RumbleFlameThrowerSpray (1.0.0.132 script, a tick of Flamespitter). The 1.0.0.150 record turns its hit effect off
-- (HaveHitEffect 0, rumble_gun_unit_impact.troy still named) and the 150 stub of this script preloads a new buff, RumbleFlameThrowerBurn, whose
-- own stub preloads rumble_gun_unit_impact: in 150 the script draws the burst on each unit the tick hits. Riot's server sent it bound to the
-- unit, no bone, one entry per unit hit in one packet per tick (1.0.0.152 replays 432f7b1c and 52e0563c: 156 Flamespitters, the burst after
-- 156 of them; no 1.0.0.150/151 replay has a Rumble). The burn buff itself was never sent to the client (no BuffAdd2 of that name), so only the
-- burst is drawn here.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Append = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "rumble_gun_unit_impact.troy", Flags = 0,
        EffectIDVar = "Burn150", TargetObjectVar = "Target", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
  } },
}
