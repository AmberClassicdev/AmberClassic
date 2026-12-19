-- NOT RETAIL. Perseverance inactive, 1.0.0.150: a timer. GarenRecouperateOn.lua adds and renews it (10 s) and takes the regeneration
-- away; this file replaces the 1.0.0.132 one, whose own hooks renewed it for 7 s on any damage or crowd control.
OnBuffActivateBuildingBlocks = {
  {Function = BBSpellBuffRemove, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "GarenRecouperate1", ResetDuration = 0}},
}
