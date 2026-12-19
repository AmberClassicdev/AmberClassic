-- Syndra: the three spheres that orbit her (LoL Wikia, Syndra, revision of 2012-09-30: "the three spheres that orbit Syndra").
-- NOT RETAIL: written for Amberline (150/scripts/README.md). The name and every effect are the 1.0.0.150 stub's: Syndra_R_Spheres for her
-- team and Syndra_R_SpheresEnemy for the other, the _Q5 names once Dark Sphere is rank 5, and at her death Syndra_Orbs_Death_JusticarAlly /
-- JusticarEnemy. Choice: the stub names the death effect only with the Justicar skin's names (skin 1 of the 1.0.0.150 character file), so
-- the other skins play the plain Syndra_Orbs_Death, which the client also has. The effect ids are in CharVars: Unleashed Power takes the
-- spheres away while they fly (SyndraR.lua) and SyndraRTimer puts this buff back.
PersistsThroughDeath = true
OnBuffActivateBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "QLevel", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBIf, Params = { Src1Var = "QLevel", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Fifth", DestVarTable = "InstanceVars", SrcValue = 1 } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Syndra_R_Spheres_Q5.troy", EffectNameForOtherTeam = "Syndra_R_SpheresEnemy_Q5.troy",
        Flags = 0, EffectIDVar = "SyndraOrbit", EffectIDVarTable = "CharVars", EffectID2Var = "SyndraOrbit2", EffectID2VarTable = "CharVars",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Fifth", DestVarTable = "InstanceVars", SrcValue = 0 } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Syndra_R_Spheres.troy", EffectNameForOtherTeam = "Syndra_R_SpheresEnemy.troy",
        Flags = 0, EffectIDVar = "SyndraOrbit", EffectIDVarTable = "CharVars", EffectID2Var = "SyndraOrbit2", EffectID2VarTable = "CharVars",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SyndraOrbit", EffectIDVarTable = "CharVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SyndraOrbit2", EffectIDVarTable = "CharVars" } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 1, TrackTimeVar = "LastCheck", TrackTimeVarTable = "InstanceVars",
      ExecuteImmediately = false }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Fifth", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBGetSlotSpellInfo, Params = { DestVar = "QNow", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
          OwnerVar = "Owner", Function = GetSlotSpellLevel } },
      { Function = BBIf, Params = { Src1Var = "QNow", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
          { Function = BBIfNotHasBuff, Params = { OwnerVar = "Owner", CasterVar = "Owner", BuffName = "SyndraRTimer" }, SubBlocks = {
          { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SyndraOrbit", EffectIDVarTable = "CharVars" } },
          { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SyndraOrbit2", EffectIDVarTable = "CharVars" } },
            { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
            { Function = BBGetSlotSpellInfo, Params = { DestVar = "QLevel", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
                OwnerVar = "Owner", Function = GetSlotSpellLevel } },
            { Function = BBIf, Params = { Src1Var = "QLevel", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
              { Function = BBSetVarInTable, Params = { DestVar = "Fifth", DestVarTable = "InstanceVars", SrcValue = 1 } },
              { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Syndra_R_Spheres_Q5.troy", EffectNameForOtherTeam = "Syndra_R_SpheresEnemy_Q5.troy",
                  Flags = 0, EffectIDVar = "SyndraOrbit", EffectIDVarTable = "CharVars", EffectID2Var = "SyndraOrbit2", EffectID2VarTable = "CharVars",
                  TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
                  FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
            } },
            { Function = BBElse, Params = {}, SubBlocks = {
              { Function = BBSetVarInTable, Params = { DestVar = "Fifth", DestVarTable = "InstanceVars", SrcValue = 0 } },
              { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Syndra_R_Spheres.troy", EffectNameForOtherTeam = "Syndra_R_SpheresEnemy.troy",
                  Flags = 0, EffectIDVar = "SyndraOrbit", EffectIDVarTable = "CharVars", EffectID2Var = "SyndraOrbit2", EffectID2VarTable = "CharVars",
                  TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
                  FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
            } },
          } },
        } },
      } },
    } },
  } },
}
BuffOnDeathBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SyndraOrbit", EffectIDVarTable = "CharVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SyndraOrbit2", EffectIDVarTable = "CharVars" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "SyndraSkin" } },
  { Function = BBIf, Params = { Src1Var = "SyndraSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Syndra_Orbs_Death_JusticarAlly.troy", EffectNameForOtherTeam = "Syndra_Orbs_Death_JusticarEnemy.troy",
        Flags = 0, EffectIDVar = "DeathFx", EffectID2Var = "DeathFx2",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Syndra_Orbs_Death.troy",
        Flags = 0, EffectIDVar = "DeathFx",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  } },
}
BuffOnResurrectBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "QLevel", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBIf, Params = { Src1Var = "QLevel", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Fifth", DestVarTable = "InstanceVars", SrcValue = 1 } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Syndra_R_Spheres_Q5.troy", EffectNameForOtherTeam = "Syndra_R_SpheresEnemy_Q5.troy",
        Flags = 0, EffectIDVar = "SyndraOrbit", EffectIDVarTable = "CharVars", EffectID2Var = "SyndraOrbit2", EffectID2VarTable = "CharVars",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Fifth", DestVarTable = "InstanceVars", SrcValue = 0 } },
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Syndra_R_Spheres.troy", EffectNameForOtherTeam = "Syndra_R_SpheresEnemy.troy",
        Flags = 0, EffectIDVar = "SyndraOrbit", EffectIDVarTable = "CharVars", EffectID2Var = "SyndraOrbit2", EffectID2VarTable = "CharVars",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  } },
}
