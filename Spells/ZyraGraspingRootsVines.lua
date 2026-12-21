-- Zyra, Grasping Roots (E): the line of vines, set one per step (see ZyraGraspingRoots). NOT RETAIL: written for Amberline.
-- Riot 1.0.0.150/152 (208 casts): vines 1 to 5 at 787, 647, 507, 367 and 227 units from the cast, 0.1236 s apart (30 Hz ticks), after the
-- first one (927) the cast itself sets.
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Var = "RootsStart", Src2VarTable = "CharVars", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Elapsed" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "ZyraSkin" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Ahead", SrcVar = "RootsAhead", SrcVarTable = "CharVars" } },
  { Function = BBIf, Params = { Src1Var = "RootsNext", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Elapsed", Value2 = 0.1136, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "VinePos", SrcVar = "RootsVine1", SrcVarTable = "CharVars" } },
      { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RootsNext", SrcValue = 2 } },
      { Function = BBIf, Params = { Src1Var = "ZyraSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_E_sequence_impact_hellvine.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing",
            PosVar = "VinePos", OrientTowardsVar = "Ahead", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
            FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false,
            UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_E_sequence_impact.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing",
            PosVar = "VinePos", OrientTowardsVar = "Ahead", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
            FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false,
            UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
      } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "RootsNext", Src1VarTable = "CharVars", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Elapsed", Value2 = 0.2372, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "VinePos", SrcVar = "RootsVine2", SrcVarTable = "CharVars" } },
      { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RootsNext", SrcValue = 3 } },
      { Function = BBIf, Params = { Src1Var = "ZyraSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_E_sequence_impact_hellvine.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing",
            PosVar = "VinePos", OrientTowardsVar = "Ahead", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
            FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false,
            UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_E_sequence_impact.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing",
            PosVar = "VinePos", OrientTowardsVar = "Ahead", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
            FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false,
            UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
      } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "RootsNext", Src1VarTable = "CharVars", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Elapsed", Value2 = 0.3608, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "VinePos", SrcVar = "RootsVine3", SrcVarTable = "CharVars" } },
      { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RootsNext", SrcValue = 4 } },
      { Function = BBIf, Params = { Src1Var = "ZyraSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_E_sequence_impact_hellvine.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing",
            PosVar = "VinePos", OrientTowardsVar = "Ahead", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
            FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false,
            UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_E_sequence_impact.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing",
            PosVar = "VinePos", OrientTowardsVar = "Ahead", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
            FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false,
            UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
      } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "RootsNext", Src1VarTable = "CharVars", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Elapsed", Value2 = 0.4844, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "VinePos", SrcVar = "RootsVine4", SrcVarTable = "CharVars" } },
      { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RootsNext", SrcValue = 5 } },
      { Function = BBIf, Params = { Src1Var = "ZyraSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_E_sequence_impact_hellvine.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing",
            PosVar = "VinePos", OrientTowardsVar = "Ahead", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
            FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false,
            UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_E_sequence_impact.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing",
            PosVar = "VinePos", OrientTowardsVar = "Ahead", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
            FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false,
            UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
      } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "RootsNext", Src1VarTable = "CharVars", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Elapsed", Value2 = 0.6080, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "VinePos", SrcVar = "RootsVine5", SrcVarTable = "CharVars" } },
      { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RootsNext", SrcValue = 6 } },
      { Function = BBIf, Params = { Src1Var = "ZyraSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_E_sequence_impact_hellvine.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing",
            PosVar = "VinePos", OrientTowardsVar = "Ahead", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
            FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false,
            UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_E_sequence_impact.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing",
            PosVar = "VinePos", OrientTowardsVar = "Ahead", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
            FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false,
            UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
      } },
    } },
  } },
}
