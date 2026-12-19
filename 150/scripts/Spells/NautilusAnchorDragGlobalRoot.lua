-- Nautilus, Dredge Line: the hooked enemy is rooted for 1 s (see NautilusAnchorDrag.lua). NOT RETAIL: written for Amberline.
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanMove } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCanMove } },
}
