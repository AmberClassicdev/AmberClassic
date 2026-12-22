-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Whirling Death's axes. Each unit struck takes DravenRCast's Effect1 (175/275/375) + Coefficient (1.1) bonus attack damage physical
-- damage, 8% less for each unit struck before it in the pass, down to Effect2 (40)%: the release guide's "8% less damage for each unit
-- hit, down to a minimum of 40%". The first champion struck turns the axes back (BBTurnLineMissile, a native written for these scripts);
-- the turn starts a new pass at full damage. On the way back the axes fly to Draven and end there.
-- The turn is not instant: the 150 DravenR file sets LineMissileBounces, LineMissileUsesAccelerationForBounce and MissileAccel 4500, so the
-- axes brake, stop and come back ("slowly reverses direction", the 150 tooltip). The clients are told the new end of the line with the 150
-- client's ChangeMissileTarget packet. Lead 835 is how far past the turn request the line ends, the figure the RiotZed 4.17 kit fitted to
-- captured traffic; no 2012 figure is known.
-- Shapes as Riot's 1.0.0.151 traffic: draven_r_tar.troy on the struck unit's spine (486 of 486); the recall sound unbound, aimed at Draven
-- (36 of 36). It is put where the champion was struck (the bytes of its position were not checked against that unit: a choice).
-- Soul Reaver Draven (skin 1) has his own impacts: the 150 client preloads draven_r_tar_shadow in this stub beside the base ones and ships the files, drawn
-- with the skin's own textures. Riot's 1.0.0.148 replay with the skin shows them.
TargetExecuteBuildingBlocks = {
  { Function = BBMath, Params = { Src1Var = "RHits", Src1VarTable = "CharVars", Src1Value = 0, Src2Value = -0.08, MathOp = MO_MULTIPLY, DestVar = "Factor" } },
  { Function = BBMath, Params = { Src1Var = "Factor", Src1Value = 0, Src2Value = 1, MathOp = MO_ADD, DestVar = "Factor" } },
  { Function = BBMath, Params = { Src1Var = "Factor", Src1Value = 0, Src2Var = "RFloor", Src2VarTable = "CharVars", Src2Value = 0, MathOp = MO_MAX, DestVar = "Factor" } },
  { Function = BBMath, Params = { Src1Var = "RDamage", Src1VarTable = "CharVars", Src1Value = 0, Src2Var = "Factor", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Damage" } },
  { Function = BBApplyDamage, Params = { TargetVar = "Target", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 0, DamageVar = "Damage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "DravenSkin" } },
  { Function = BBIf, Params = { Src1Var = "DravenSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "draven_r_tar_shadow.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "spine", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "draven_r_tar.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "spine", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  } },
  -- And the base one again, whatever the skin (Riot's replays: twice on 238 hits of 248 in 1.0.0.151; with Soul Reaver, in 1.0.0.148, the
  -- skin's once and the base one once on 35 of 38). Why ten had one only is not known.
  { Function = BBSpellEffectCreate, Params = { EffectName = "draven_r_tar.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "spine", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBMath, Params = { Src1Var = "RHits", Src1VarTable = "CharVars", Src1Value = 0, Src2Value = 1, MathOp = MO_ADD, DestVarTable = "CharVars", DestVar = "RHits" } },
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
    { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "RTurned", Value2 = false, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBTurnLineMissile, Params = { MissileIDVar = "MissileNetworkID", MissileID = 0, Lead = 835 } },
      { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "TurnPos" } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "draven_r_missile_recall_sound.troy", BindObjectVar = "Nothing", PosVar = "TurnPos", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
      { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DravenRDoublecast", ResetDuration = 0 } },
    } },
  } },
}
SpellOnMissileEndBuildingBlocks = {
  { Function = BBSpellEffectCreate, Params = { EffectName = "draven_r_missile_end_sound.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DravenRDoublecast", ResetDuration = 0 } },
}
