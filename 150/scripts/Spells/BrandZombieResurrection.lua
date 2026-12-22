-- Zombie Brand rises from his grave (skin 4). NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Internal, added when he comes back to life (Patches/CharScriptBrand.lua). The 1.0.0.150 character script preloads
-- BrandZombieResurrection, an empty stub in the client; the clip Respawn is in the skin's 1.0.0.150 blend file.
-- Riot's servers (one 1.0.0.151 replay with the skin, nine deaths): Idle1 is replaced by Respawn as he comes back, and given back when he
-- first walks off, 0.6 to 6.8 s later. Read here as the first pass that finds him moving.
OnBuffActivateBuildingBlocks = {
  { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Idle1", OverrideAnim = "Respawn", OwnerVar = "Owner" } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Idle1", OwnerVar = "Owner" } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetStatus, Params = { TargetVar = "Owner", DestVar = "Moving", Status = IsMoving } },
  { Function = BBIf, Params = { Src1Var = "Moving", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
  } },
}
