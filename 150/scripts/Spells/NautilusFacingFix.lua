-- Nautilus, Dredge Line: the hold while the anchor flies (see NautilusAnchorDrag.lua). NOT RETAIL: written for Amberline.
-- Hidden. Nautilus neither moves nor attacks and holds the clip Spell1_idle until the anchor lands or ends (the missile removes this buff).
OnBuffActivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanAttack } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanMove } },
  -- Played once (flags 0, 44 of 44 in Riot's 1.0.0.150/151 replays); the overrides below keep it on idle and run.
  { Function = BBPlayAnimation, Params = { AnimationName = "Spell1_idle", TargetVar = "Owner", ScaleTime = 1.5, Lock = false, Blend = true, Loop = false } },
  { Function = BBOverrideAnimation, Params = { OwnerVar = "Owner", ToOverrideAnim = "Idle1", OverrideAnim = "Spell1_idle" } },
  { Function = BBOverrideAnimation, Params = { OwnerVar = "Owner", ToOverrideAnim = "Run", OverrideAnim = "Spell1_idle" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanAttack } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanMove } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCanAttack } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCanMove } },
  { Function = BBClearOverrideAnimation, Params = { OwnerVar = "Owner", ToOverrideAnim = "Idle1" } },
  { Function = BBClearOverrideAnimation, Params = { OwnerVar = "Owner", ToOverrideAnim = "Run" } },
}
