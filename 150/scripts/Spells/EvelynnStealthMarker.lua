-- NOT RETAIL. Shadow Walk's stealth, 1.0.0.150, the buff EvelynnStealthMarker (the 150 file keeps globals only: BuffName EvelynnStealthMarker,
-- Evelynn_ShadowWalk.dds). Riot's 1.0.0.151 servers sent the stealth under this name (12 replays of the 151 patch, which changed nothing of
-- Evelynn's: 196 BuffAdd2 of EvelynnStealthMarker, none of ShadowWalk), with evelyn_invis_cas.troy as it begins and evelyn_invis_exit_cas.troy as
-- it ends (182 and 183 FXCreateGroup), the effects the 150 ShadowWalkRestealthFadeout and ShadowWalkRevealedDebuff files preload. Added and
-- removed by EvelynnPassive. While it lasts Evelynn is stealthed, regains 1% of her maximum mana each second (1.0.0.143 notes), and every
-- enemy champion within 700 (1.0.0.146 notes: detection radius 750 -> 700) sees her: a 0.5 s bubble on her, for that champion's team,
-- that reveals her alone and pierces stealth, renewed on each update. The fade to 0.3 over 0.5 s and back to 1 over 0.25 s follows the
-- RiotZed public source (its 4.17 traffic notes); the 132 old Shadow Walk faded to 0.2.
-- evelynn_ring_green.troy (preloaded by the 150 EvelynnStealthRing) shows the 700 range on her, for her client only, while no enemy
-- champion reveals her; it goes while one does and comes back after (the RiotZed public source's 4.16/4.17 traffic claims).
-- A nearby enemy champion reveals her only where his team sees her spot: in a bush or in fog for that team she stays hidden (the
-- Evelynn page of the wiki, revision of 11 November 2012: no red eye "if Evelynn is in the fog of war for the enemy. For example, if
-- Evelynn is standing in the bush ... until the enemy champion has some form of vision inside the bush"), so the bubble is added only
-- when BBSpotSeenByTeam150 says that team sees her spot. A stealthed enemy champion within range still reveals her (same page).
-- Every enemy champion within 1000 carries EvelynnWarning from her, which draws the yellow or red eye above him for her client and the
-- "!" over her (EvelynnWarning.lua). The 1000 is this file's choice: the wiki gives no distance for the yellow eye.
-- Riot's servers replace her Run by Run2 with the buff and give it back with its end (11 replays of 1.0.0.151 and 152, skins 0, 1 and 3).
OnBuffActivateBuildingBlocks = {
  {Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Run", OverrideAnim = "Run2", OwnerVar = "Owner"}},
  -- Unbound, at her feet, aimed at nothing, as Riot's 1.0.0.151 traffic sends it (182 of 182; evelyn_invis_exit_cas.troy the same with FacesTarget, 183 of 183).
  {Function = BBGetUnitPosition, Params = {UnitVar = "Owner", PositionVar = "InPos"}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "InPos", EffectName = "evelyn_invis_cas.troy", Flags = 0, EffectIDVar = "In",
    TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
    FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  {Function = BBPushCharacterFade, Params = {TargetVar = "Owner", FadeAmount = 0.3, fadeTime = 0.5, IDVar = "ID", IDVarTable = "InstanceVars"}},
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = true, Status = SetStealthed}},
  {Function = BBSetVarInTable, Params = {DestVar = "RingOn", DestVarTable = "InstanceVars", SrcValue = false}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBClearOverrideAnimation, Params = {ToOverrideAnim = "Run", OwnerVar = "Owner"}},
  {Function = BBGetUnitPosition, Params = {UnitVar = "Owner", PositionVar = "OutPos"}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Nothing", PosVar = "OutPos", EffectName = "evelyn_invis_exit_cas.troy", Flags = 0, EffectIDVar = "Out",
    TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
    FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FacesTarget = true}},
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = false, Status = SetStealthed}},
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Ring", EffectIDVarTable = "InstanceVars"}},
  {Function = BBPushCharacterFade, Params = {TargetVar = "Owner", FadeAmount = 1, fadeTime = 0.25, IDVar = "ID", IDVarTable = "InstanceVars"}},
}
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = true, Status = SetStealthed}},
}
BuffOnUpdateActionsBuildingBlocks = {
  {Function = BBExecutePeriodically, Params = {TimeBetweenExecutions = 1, TrackTimeVar = "LastMana", TrackTimeVarTable = "InstanceVars",
    ExecuteImmediately = false}, SubBlocks = {
    {Function = BBGetPAROrHealth, Params = {DestVar = "MaxMana", OwnerVar = "Owner", Function = GetMaxPAR, PARType = PAR_MANA}},
    {Function = BBMath, Params = {Src1Var = "MaxMana", Src1Value = 0, Src2Value = 0.01, DestVar = "Mana", MathOp = MO_MULTIPLY}},
    {Function = BBIncPAR, Params = {TargetVar = "Owner", Delta = 0, PARType = PAR_MANA, DeltaVar = "Mana"}},
  }},
  {Function = BBSetVarInTable, Params = {DestVar = "Near", SrcValue = false}},
  {Function = BBForEachUnitInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "Owner", Range = 700, Flags = "AffectEnemies AffectHeroes ",
    IteratorVar = "Unit", InclusiveBuffFilter = true}, SubBlocks = {
    {Function = BBSpotSeenByTeam150, Params = {ViewerVar = "Unit", TargetVar = "Owner", ResultVar = "SpotSeen"}},
    {Function = BBIf, Params = {Src1Var = "SpotSeen", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBSetVarInTable, Params = {DestVar = "Near", SrcValue = true}},
      {Function = BBGetTeamID, Params = {TargetVar = "Unit", DestVar = "SeerTeam"}},
      {Function = BBAddUnitPerceptionBubble, Params = {TeamVar = "SeerTeam", Radius = 50, TargetVar = "Owner", Duration = 0.5,
        SpecificUnitsClientOnlyVar = "Nothing", RevealSpecificUnitOnlyVar = "Owner", RevealSteath = true, BubbleIDVar = "Seen"}},
    }},
  }},
  {Function = BBForEachUnitInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "Owner", Range = 1000, Flags = "AffectEnemies AffectHeroes ",
    IteratorVar = "Unit", InclusiveBuffFilter = true}, SubBlocks = {
    {Function = BBSpellBuffAdd, Params = {TargetVar = "Unit", AttackerVar = "Owner", BuffName = "EvelynnWarning", BuffAddType = BUFF_RENEW_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0.5, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true}},
  }},
  {Function = BBIf, Params = {Src1Var = "Near", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBIf, Params = {Src1Var = "RingOn", Src1VarTable = "InstanceVars", Value2 = true, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Ring", EffectIDVarTable = "InstanceVars"}},
      {Function = BBSetVarInTable, Params = {DestVar = "RingOn", DestVarTable = "InstanceVars", SrcValue = false}},
    }},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBIf, Params = {Src1Var = "RingOn", Src1VarTable = "InstanceVars", Value2 = true, CompareOp = CO_NOT_EQUAL}, SubBlocks = {
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "evelynn_ring_green.troy", Flags = 0, EffectIDVar = "Ring",
        EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = true, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
      {Function = BBSetVarInTable, Params = {DestVar = "RingOn", DestVarTable = "InstanceVars", SrcValue = true}},
    }},
  }},
}
