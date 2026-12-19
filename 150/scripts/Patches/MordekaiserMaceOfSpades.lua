-- NOT RETAIL. MordekaiserMaceOfSpades, Mace of Spades (Q) (1.0.0.132 script) with the ward fix of the 1.0.0.150 notes (V1.0.0.150: "Fixed:
-- Mace of Spades now damages wards properly."). The 132 BuffOnHitUnit turns the swing into a spell hit (MordekaiserMaceOfSpadesDmg) on any AI
-- unit but a turret and zeroes the swing; a ward's own script lets only a basic attack through (1 damage), so the empowered swing did nothing to
-- a ward and was spent. Reconstruction, as for Poppy's Devastating Blow (Patches/PoppyDevastatingBlow.lua): a ward (the SharedWardBuff marker
-- every ward carries) is struck like a turret, by the plain swing, which a ward takes; that the mace is then kept, as on a turret, is not in
-- any note.
Patches = {
  { Global = "BuffOnHitUnitBuildingBlocks", Function = "BBIf", Where = { Src1Var = "Target", CompareOp = "CO_IS_NOT_AI" },
    Before = {
      { Function = BBSetVarInTable, Params = { DestVar = "OnWard150", SrcValue = false } },
      { Function = BBIfHasBuff, Params = { OwnerVar = "Target", AttackerVar = "Nothing", BuffName = "SharedWardBuff" }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "OnWard150", SrcValue = true } },
      } },
    } },
  { Global = "BuffOnHitUnitBuildingBlocks", Function = "BBElseIf", Where = { Src1Var = "Target", CompareOp = "CO_IS_TYPE_TURRET" },
    Before = {
      { Function = BBElseIf, Params = { Src1Var = "OnWard150", Value2 = true, CompareOp = CO_EQUAL } },
    } },
}
