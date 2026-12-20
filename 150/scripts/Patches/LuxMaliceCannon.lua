-- NOT RETAIL. Final Spark: the 1.0.0.132 script creates LuxMaliceCannon_beammiddle.troy unbound at 1650 units in front of Lux, with no
-- fog-of-war team and FOWVisibilityRadius 0, so our server sent it only to teams that see that exact point: an enemy hit by the beam who did
-- not see its middle got no beam middle (our trace from the enemy seat: 0/1). Riot's spectator stream carries it on every cast (1.0.0.151
-- replays 22/22 seen as enemy, 43/43 as ally; 1.0.0.150 replays 27/27); the 1.0.0.150 stub preloads it. The 151 notes change only the beam's
-- angle past the map's edge. Choice without source (which players Riot's server sent it to is not in a spectator replay): the point's sight
-- radius is half the beam, 1650, so a team that sees a point within 1650 of the middle (the whole beam) gets it.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "LuxMaliceCannon_beammiddle.troy" },
    Set = { FOWVisibilityRadius = 1650 } },
}
