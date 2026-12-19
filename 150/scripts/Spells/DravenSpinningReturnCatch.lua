-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- A Spinning Axe on its way down (one buff per axe on Draven, hidden). It lands 1.2 s after the hit (DravenSpinningReturn's
-- MissileFixedTravelTime) and lies 1.2 s. Draven standing within 100 of the point (DravenSpinningReturn's CastRadius, read at run time)
-- once it has landed catches it: an axe back in hand (DravenSpinningAttack, renewed when he holds two) and Blood Rush's cooldown
-- reset (the release notes: "Catching a Spinning Axe refreshes its cooldown").
-- The landing point shows draven_q_reticle.troy to everyone and draven_q_reticle_self.troy to Draven's team (both preloaded by the 150
-- DravenSpinningReturn file; who sees which follows the RiotZed 4.17 kit's captured traffic). The catch plays spell1_Rarm_catch, a clip of
-- the 150 Draven_Base.blnd.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "LandPos", RequiredVarTable = "InstanceVars" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBSetVarInTable, Params = { DestVar = "LandPos", SrcVar = "LandPos", SrcVarTable = "InstanceVars" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "draven_q_reticle.troy", BindObjectVar = "Nothing", PosVar = "LandPos", TargetObjectVar = "Nothing", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "ReticleAll", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "draven_q_reticle_self.troy", BindObjectVar = "Nothing", PosVar = "LandPos", TargetObjectVar = "Owner", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Reticle", EffectIDVarTable = "InstanceVars" } },
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Flight", Effect = 0, DataField = "MissileFixedTravelTime", SpellName = "DravenSpinningReturn" } },
  { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Var = "Flight", Src2Value = 0, MathOp = MO_ADD, DestVarTable = "InstanceVars", DestVar = "LandTime" } },
  { Function = BBGetSpellEffect, Params = { DestVarTable = "InstanceVars", DestVar = "CatchRadius", Effect = 0, DataField = "CastRadius", SpellName = "DravenSpinningReturn" } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Reticle", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "ReticleAll", EffectIDVarTable = "InstanceVars" } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBIf, Params = { Src1Var = "Now", Src2VarTable = "InstanceVars", Src2Var = "LandTime", CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBDistanceBetweenObjectAndPoint, Params = { ObjectVar = "Owner", PointVarTable = "InstanceVars", PointVar = "LandPos", DestVar = "Distance" } },
    { Function = BBIf, Params = { Src1Var = "Distance", Src2VarTable = "InstanceVars", Src2Var = "CatchRadius", CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
        { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
        { Function = BBSetVarInTable, Params = { DestVar = "LandPos", SrcVar = "LandPos", SrcVarTable = "InstanceVars" } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "draven_q_reticlecatchsuccess.troy", BindObjectVar = "Nothing", PosVar = "LandPos", TargetObjectVar = "Nothing", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "draven_qcatch_indicator.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "R_Hand", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DravenSpinningAttack", BuffAddType = BUFF_STACKS_AND_RENEWS, BuffType = BUFF_CombatEnchancer, Duration = 5.75, MaxStack = 2, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
        { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 1, Src = 0, BroadcastEvent = false } },
        { Function = BBPlayAnimation, Params = { AnimationName = "spell1_Rarm_catch", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = true, Lock = false } },
        { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
      } },
    } },
  } },
}
