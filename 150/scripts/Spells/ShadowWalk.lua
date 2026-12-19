-- NOT RETAIL. Shadow Walk's stealth, 1.0.0.150 (the 1.0.0.132 ShadowWalk was the old W; the 150 file keeps globals only). Added and
-- removed by EvelynnPassive. While it lasts Evelynn is stealthed, regains 1% of her maximum mana each second (1.0.0.143 notes), and every
-- enemy champion within 700 (1.0.0.146 notes: detection radius 750 -> 700) sees her: a 0.5 s bubble on her, for that champion's team,
-- that reveals her alone and pierces stealth, renewed on each update. The fade to 0.3 over 0.5 s and back to 1 over 0.25 s follows the
-- RiotZed public source (its 4.17 traffic notes); the 132 old Shadow Walk faded to 0.2.
-- evelynn_ring_green.troy (preloaded by the 150 EvelynnStealthRing) shows the 700 range on her, for her client only, while no enemy
-- champion is within it; it goes while one is and comes back after (the RiotZed public source's 4.16/4.17 traffic claims).
OnBuffActivateBuildingBlocks = {
  {Function = BBPushCharacterFade, Params = {TargetVar = "Owner", FadeAmount = 0.3, fadeTime = 0.5, IDVar = "ID", IDVarTable = "InstanceVars"}},
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = true, Status = SetStealthed}},
  {Function = BBSetVarInTable, Params = {DestVar = "RingOn", DestVarTable = "InstanceVars", SrcValue = false}},
}
OnBuffDeactivateBuildingBlocks = {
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
    {Function = BBSetVarInTable, Params = {DestVar = "Near", SrcValue = true}},
    {Function = BBGetTeamID, Params = {TargetVar = "Unit", DestVar = "SeerTeam"}},
    {Function = BBAddUnitPerceptionBubble, Params = {TeamVar = "SeerTeam", Radius = 50, TargetVar = "Owner", Duration = 0.5,
      SpecificUnitsClientOnlyVar = "Nothing", RevealSpecificUnitOnlyVar = "Owner", RevealSteath = true, BubbleIDVar = "Seen"}},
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
