-- NOT RETAIL. Thundering Blow's knock back (1.0.0.150): the target cannot act while it flies (the 150 file's BuffName is Stun).
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = true, Status = SetStunned}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = false, Status = SetStunned}},
}
