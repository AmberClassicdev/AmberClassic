-- NOT RETAIL. OrianaSpellSword (1.0.0.132 script, Clockwork Windup) with the tooltip number the 1.0.0.150 tooltip adds. The 150 buff tooltip
-- (game_buff_tooltip_OrianaSpellSword) reads "Orianna's basic attacks deal @f2@ plus @f1@% of her Ability Power as bonus magic damage"; the
-- 132 script fills @f2@ (base damage) and @f3@ (total) only. @f1@ is the ratio of 1.0.0.142, "Ability power ratio reduced to 0.15 from 0.2"
-- (Orianna's patch history on the League of Legends wiki), shown as a percentage. The damage numbers themselves are rows
-- (BbScriptOverrides.Line150.OtoR.Orianna.cs).
-- BuffOnSpellCast also marks where Command: Shockwave (slot 3) goes off, half a second before OrianaDetonateCommand runs. R can be cast in the last
-- 0.2 s of the ball's flight (OrianaIzuna.lua); its place is then the landing point, with the two unbound indicators the script gives a ball on
-- the ground. Riot's four casts of R in flight (ef6436cb at 1449.58 s; two in 7f4591bb and one in 399c5737, 1.0.0.151) sent Oriana_Shockwave_nova at
-- the landing point, and ef6436cb shows OrianaVacuumIndicatorSelfRing and SelfNoRing there, bound to nothing.
Patches = {
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBSetBuffToolTipVar", Where = { ValueVar = "BaseDamage", Index = 2 },
    Before = {
      { Function = BBSetBuffToolTipVar, Params = { Value = 15, Index = 1 } },
    } },
  { Global = "BuffOnSpellCastBuildingBlocks", Function = "BBIf", Where = { Src1Var = "Deployed", Value2 = false },
    Before = {
      { Function = BBIf, Params = { Src1Var = "BallNear", Src1VarTable = "CharVars", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "Deployed", SrcValue = true } },
        { Function = BBSetVarInTable, Params = { DestVar = "TargetPos", SrcVar = "BallLanding", SrcVarTable = "CharVars" } },
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", EffectName = "OrianaVacuumIndicatorSelfNoRing.troy", Flags = 0,
          EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Owner",
          SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10,
          SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, BindFlexToOwnerPAR = false,
          PersistsThroughReconnect = false, BoneName = "root", PosVar = "TargetPos", TargetPosVar = "TargetPos" } },
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", EffectName = "OrianaVacuumIndicatorSelfRing.troy", Flags = 0,
          EffectIDVar = "Particle", EffectIDVarTable = "InstanceVars", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Owner",
          SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10,
          SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, BindFlexToOwnerPAR = false,
          PersistsThroughReconnect = false, BoneName = "root", PosVar = "TargetPos", TargetPosVar = "TargetPos" } },
        { Function = BBSetVarInTable, Params = { DestVar = "UltimateType", DestVarTable = "CharVars", SrcValue = 5 } },
        { Function = BBSetVarInTable, Params = { DestVar = "UltimateTargetPos", DestVarTable = "CharVars", SrcVar = "TargetPos" } },
      } },
    } },
}
