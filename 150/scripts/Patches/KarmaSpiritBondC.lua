-- NOT RETAIL. Spirit Bond on an enemy (KarmaSpiritBondC, the 1.0.0.132 script): OnBuffActivate stores Karma's team in TeamOfOwner
-- (BBGetTeamID TargetVar Attacker) but its two sound creates name FOWTeamOverrideVar "TeamOfAttacker", a variable this script never sets
-- (KarmaSpiritBond, the ally version, sets it). With no team the engine takes the bound unit's team (the enemy), so the enemy got
-- KarmaSpiritBondSoundGreen. Riot's traffic (1.0.0.151 spectator replays, seen from Order with a Chaos Karma: 10/10 bonds send
-- KarmaSpiritBondSoundRed to Order, 6 of them on an Order unit through KarmaSpiritBondC) gives the enemy the red sound. The 150 replays
-- have no Karma and the 151 notes say nothing of this sound, so the 151 traffic is taken. Choice without source: Karma's own team keeps the
-- green sound, as in the ally version and as the beam of this same script does (TeamOfOwner).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "KarmaSpiritBondSoundGreen.troy" },
    Set = { FOWTeamOverrideVar = "TeamOfOwner" }, Count = 2 },
}
