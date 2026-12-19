-- NOT RETAIL. PoppyDevastatingBlow, Devastating Blow (Q) (1.0.0.132 script) with the ward fix of the 1.0.0.150 notes (wiki of October 2012,
-- V1.0.0.150: "Fixed: Devastating Blow now damages wards properly."; Poppy/Patch_history dates it V1.0.0.140: "Bug Fix: Incorrectly damaging
-- wards."). The 132 BuffOnHitUnit turns the whole swing into a spell hit on any unit but a turret and zeroes the swing; a ward's own script
-- (SightWard, VisionWard, WriggleLantern BuffOnPreDamage) lets only a basic attack through (1 damage), so the empowered swing did nothing to a
-- ward and was spent. Reconstruction: a ward (the SharedWardBuff marker every ward carries, asked as SummonerTeleport asks it) is struck like a
-- turret, by the plain swing, which a ward takes; that the empowered attack is then kept, as on a turret, is not in any note.
Patches = {
  { Global = "BuffOnHitUnitBuildingBlocks", Function = "BBIf", Where = { Src1Var = "Target", CompareOp = "CO_IS_TYPE_AI" },
    Blocks = {
      { Function = BBIfNotHasBuff, Params = { OwnerVar = "Target", CasterVar = "Nothing", BuffName = "SharedWardBuff" },
        SubBlocks = { { Function = "Matched" } } },
    } },
}
