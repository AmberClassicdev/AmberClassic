-- NOT RETAIL. SightWardStealth, the invisibility of a placed ward (Sight Ward, Vision Ward, Wriggle's Lantern). The 1.0.0.132 wards add Stealth;
-- the 1.0.0.150 stubs of SightWard and VisionWard preload this buff instead, and Riot's 1.0.0.150 and 1.0.0.151 replays add it to
-- every ward 2 s after its placement (type BUFF_Invisibility, 600 s) with a character fade of 0.5 over 3 s, where Stealth fades to 0.2:
-- a ward its own team sees is less transparent than a trap. The blocks are those of the 1.0.0.132 Stealth script with that fade.
OnBuffActivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetStealthed } },
  { Function = BBPushCharacterFade, Params = { TargetVar = "Owner", FadeAmount = 0.5, fadeTime = 3, IDVar = "ID", IDVarTable = "InstanceVars" } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetStealthed } },
  { Function = BBPopCharacterFade, Params = { TargetVar = "Owner", IDVar = "ID", IDVarTable = "InstanceVars" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetStealthed } },
}
BuffOnSpellCastBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "CastingBreaksStealth", Src1VarTable = "SpellVars", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "CastingBreaksStealth", Src1VarTable = "SpellVars", Value2 = false, CompareOp = CO_EQUAL } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "DoesntTriggerSpellCasts", Src1VarTable = "SpellVars", Value2 = false, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
    } },
  } },
}
