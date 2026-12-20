-- NOT RETAIL. Shadow Walk's warning, 1.0.0.150: on an enemy champion within 1000 of a stealthed Evelynn (the Attacker), renewed by her
-- EvelynnStealthMarker on each update. The 150 file keeps globals only; it preloads evelynn_yelloweye.troy, evelynn_redeye.troy and
-- ShadowWalkRevealedWarning. The Evelynn page of the wiki (revision of 11 November 2012): "there will be an eye hovering above the enemy's
-- model, that is only viewable by Evelynn ... Yellow means Evelynn is close to being revealed. Red means Evelynn is being revealed to the
-- enemy team. An exclamation symbol will appear over Evelynn, that is viewable by Evelynn and her allies, when being revealed by at least
-- one visible enemy champion." A vision ward that reveals her turns the eye red too (same page, 2013 revisions), so red is "the holder's
-- team sees her" (BBCanSeeTarget), whatever reveals her.
-- Riot's 151 servers never sent EvelynnWarning (no BuffAdd2 in 12 replays): it stays on the server (ServerOnlyBuff150), and the
-- enemy's client learns nothing of her nearness from it.
ServerOnlyBuff150 = true
local RedEye = {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "evelynn_redeye.troy", Flags = 0, BoneName = "head", EffectIDVar = "Eye",
  EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Attacker", SpecificTeamOnly = TEAM_UNKNOWN,
  UseSpecificUnit = true, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}}
local YellowEye = {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "evelynn_yelloweye.troy", Flags = 0, BoneName = "head", EffectIDVar = "Eye",
  EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Attacker", SpecificTeamOnly = TEAM_UNKNOWN,
  UseSpecificUnit = true, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}}
local RemoveEye = {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Eye", EffectIDVarTable = "InstanceVars"}}
local Gone = {Function = BBIfNotHasBuff, Params = {OwnerVar = "Attacker", CasterVar = "Attacker", BuffName = "EvelynnStealthMarker"}, SubBlocks = {
  {Function = BBSpellBuffRemoveCurrent, Params = {TargetVar = "Owner"}},
}}
local Show = {Function = BBElse, Params = {}, SubBlocks = {
  {Function = BBCanSeeTarget, Params = {ViewerVar = "Owner", TargetVar = "Attacker", ResultVar = "Seen"}},
  {Function = BBIf, Params = {Src1Var = "Seen", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBIf, Params = {Src1Var = "Color", Src1VarTable = "InstanceVars", Value2 = 2, CompareOp = CO_NOT_EQUAL}, SubBlocks = {
      RemoveEye, RedEye,
      {Function = BBSetVarInTable, Params = {DestVar = "Color", DestVarTable = "InstanceVars", SrcValue = 2}},
    }},
    {Function = BBSpellBuffAdd, Params = {TargetVar = "Attacker", AttackerVar = "Attacker", BuffName = "ShadowWalkRevealedWarning",
      BuffAddType = BUFF_RENEW_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 1, NumberOfStacks = 1,
      Duration = 0.35, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true}},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBIf, Params = {Src1Var = "Color", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_NOT_EQUAL}, SubBlocks = {
      RemoveEye, YellowEye,
      {Function = BBSetVarInTable, Params = {DestVar = "Color", DestVarTable = "InstanceVars", SrcValue = 1}},
    }},
  }},
}}
OnBuffActivateBuildingBlocks = {
  {Function = BBSetVarInTable, Params = {DestVar = "Color", DestVarTable = "InstanceVars", SrcValue = 0}},
  Gone, Show,
}
BuffOnUpdateActionsBuildingBlocks = {Gone, Show}
OnBuffDeactivateBuildingBlocks = {RemoveEye}
