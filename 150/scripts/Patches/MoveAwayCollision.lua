-- NOT RETAIL. MoveAwayCollision (1.0.0.132 script, the pull of Orianna's Command: Shockwave and the knockback of Gragas's Explosive Cask) with the
-- 1.0.0.142 change to Command: Shockwave: "Shockwave no longer stuns units for longer than the duration of the movement." (Orianna's patch
-- history on the League of Legends wiki and the 1.0.0.142 notes). OrianaDetonateCommand adds OrianaStun and MoveAwayCollision for 0.75 s, the
-- pull lasts about 0.47 s (365 units at 775). How the 1.0.0.150 script ends them is not known (the 150 client ships its scripts without
-- their hooks); here the end of the pull ends both, on a unit that holds OrianaStun only, so Gragas's knockback keeps its 1.0.0.132
-- behaviour. A unit whose pull never starts gets no move hook and keeps the 0.75 s stun, as 1.0.0.143 wants: "now stuns enemies that were
-- in the middle of a movement skill".
Patches = {
  { Global = "BuffOnMoveEndBuildingBlocks", Append = {
      { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Nothing", BuffName = "OrianaStun" }, SubBlocks = {
          { Function = BBSpellBuffClear, Params = { TargetVar = "Owner", BuffName = "OrianaStun" } },
          { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
        } },
    } },
}
