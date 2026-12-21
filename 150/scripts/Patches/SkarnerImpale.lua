-- NOT RETAIL. SkarnerImpale (1.0.0.132 script: Skarner's R) with the 1.0.0.150 change "It will no longer finish casting if the target escapes
-- the range during the cast time" (patch notes V1.0.0.150, League of Legends wiki, revision of 8 November 2012). At the cast frame
-- (TargetExecute) the centre distance to the target is compared with the spell's CastRange from the 150 data (350, centre to centre:
-- CastRangeUseBoundingBoxes is 0); beyond it the suppression, the damage and Skarner's hold are not applied. Not known and not changed here: whether
-- retail also refunded the mana or the cooldown of such a cast (this patch leaves both spent).
-- 1.0.0.150 also switched the record's hit effect off (HaveHitEffect 0) and its script, not shipped, preloads skarner_ult_tar_02.troy: Riot's
-- server drew it on the victim with Skarner's tail as the target bone (1.0.0.151 replays: 29 of 29, flags 0x20). The engine's pass does not repeat it.
local InRange = { Src1Var = "ImpaleGap", Src2Var = "ImpaleRange", CompareOp = CO_LESS_THAN_OR_EQUAL }
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "SkarnerImpale" }, Blocks = {
    { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "ImpaleTargetPos" } },
    { Function = BBDistanceBetweenObjectAndPoint, Params = { ObjectVar = "Owner", PointVar = "ImpaleTargetPos", DestVar = "ImpaleGap" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "ImpaleRange", SpellName = "SkarnerImpale", DataField = "CastRange" } },
    { Function = BBIf, Params = InRange, SubBlocks = { { Function = "Matched" } } },
  } },
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "SkarnerImpaleBuff" }, Blocks = {
    { Function = BBIf, Params = InRange, SubBlocks = { { Function = "Matched" } } },
  } },
  { Global = "TargetExecuteBuildingBlocks", Function = "BBApplyDamage", Blocks = {
    { Function = BBIf, Params = InRange, SubBlocks = { { Function = "Matched" } } },
  } },
  { Global = "TargetExecuteBuildingBlocks", Function = "BBIf", Where = { Src1Var = "HP" }, Blocks = {
    { Function = BBIf, Params = InRange, SubBlocks = { { Function = "Matched" } } },
  } },
  { Global = "TargetExecuteBuildingBlocks", Append = {
    { Function = BBIf, Params = InRange, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", TargetObjectVar = "Target", TargetBoneName = "tail_t",
          EffectName = "skarner_ult_tar_02.troy", Flags = 0, SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
          UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
    } },
  } },
}
