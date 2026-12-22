-- NOT RETAIL. RumbleGrenadeMissile, Electro Harpoon's missile (1.0.0.132 script). On a target that is not a champion the script adds RumbleGrenadeZapEffect
-- twice in one hit, at the head and after the damage, so the two beam effects of that buff were made, killed and made again. Riot's 1.0.0.151 and 152
-- servers sent them once per hit, on minions as on champions (215 rumble_taze_beam and 215 rumble_taze_beam_tar for 218 rumble_taze_tar). The add is
-- skipped while the buff of this hit is there.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "RumbleGrenadeZapEffect" }, Count = 3, Blocks = {
      { Function = BBIfNotHasBuff, Params = { OwnerVar = "Target", CasterVar = "Attacker", BuffName = "RumbleGrenadeZapEffect" }, SubBlocks = {
        { Function = "Matched" },
      } },
    } },
}
