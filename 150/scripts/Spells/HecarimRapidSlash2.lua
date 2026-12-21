-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- A Rampage stack: the next Rampage's base cooldown is shorter (see HecarimRapidSlash), and two stacks light the weapon.
-- The glow (Riot's 1.0.0.151 replays, 150 times; the 151 notes list no Hecarim change): each of the two stacks looks every half second, on Hecarim's own
-- pass, whether two are held, and lights its own pair of effects once. So the first pair comes 0 to 0.5 s after the Rampage that gave the
-- second stack (the first stack's clock) and the second pair 0.5 to 0.78 s after it (the second stack's clock); all four end with the stacks.
-- hecarim_headless_q_weapon_buf.troy goes with the base glow on every skin, his weapon named as the target bone only (383 of 383).
-- Both stacks share one buff here, so the two clocks and the two pairs sit in CharVars.
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetBuffCountFromAll, Params = { TargetVar = "Owner", BuffName = "HecarimRapidSlash2", DestVar = "Held" } },
  { Function = BBExecutePeriodically, Params = { TrackTimeVarTable = "CharVars", TrackTimeVar = "RampageClock1", ExecuteImmediately = false, TimeBetweenExecutions = 0.5 }, SubBlocks = {
   { Function = BBIf, Params = { Src1Var = "Held", Value2 = 2, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "RampageGlowShown1", Src1VarTable = "CharVars", Value2 = true, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "Hecarim_Q_buf.troy", BindObjectVar = "Owner", BoneName = "WEAPON", TargetBoneName = "WEAPON",
          Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0,
          SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner",
          EffectIDVar = "RampageGlow1", EffectIDVarTable = "CharVars" } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "hecarim_headless_q_weapon_buf.troy", BindObjectVar = "Owner", BoneName = "", TargetBoneName = "WEAPON",
          Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0,
          SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner",
          EffectIDVar = "RampageGlowHeadless1", EffectIDVarTable = "CharVars" } },
      { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RampageGlowShown1", SrcValue = true } },
    } },
   } },
  } },
  { Function = BBIf, Params = { Src1Var = "Held", Value2 = 2, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
   { Function = BBExecutePeriodically, Params = { TrackTimeVarTable = "CharVars", TrackTimeVar = "RampageClock2", ExecuteImmediately = false, TimeBetweenExecutions = 0.5 }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "RampageGlowShown2", Src1VarTable = "CharVars", Value2 = true, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "Hecarim_Q_buf.troy", BindObjectVar = "Owner", BoneName = "WEAPON", TargetBoneName = "WEAPON",
          Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0,
          SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner",
          EffectIDVar = "RampageGlow2", EffectIDVarTable = "CharVars" } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "hecarim_headless_q_weapon_buf.troy", BindObjectVar = "Owner", BoneName = "", TargetBoneName = "WEAPON",
          Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0,
          SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner",
          EffectIDVar = "RampageGlowHeadless2", EffectIDVarTable = "CharVars" } },
      { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RampageGlowShown2", SrcValue = true } },
    } },
   } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBGetBuffCountFromAll, Params = { TargetVar = "Owner", BuffName = "HecarimRapidSlash2", DestVar = "Left" } },
  { Function = BBIf, Params = { Src1Var = "Left", Value2 = 0, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "RampageGlowShown1", Src1VarTable = "CharVars", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "RampageGlow1", EffectIDVarTable = "CharVars" } },
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "RampageGlowHeadless1", EffectIDVarTable = "CharVars" } },
      { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RampageGlowShown1", SrcValue = false } },
    } },
    { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RampageClock1", SrcVar = "NoClock" } },
  } },
  { Function = BBIf, Params = { Src1Var = "Left", Value2 = 0, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "RampageGlowShown2", Src1VarTable = "CharVars", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "RampageGlow2", EffectIDVarTable = "CharVars" } },
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "RampageGlowHeadless2", EffectIDVarTable = "CharVars" } },
      { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RampageGlowShown2", SrcValue = false } },
    } },
    { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RampageClock2", SrcVar = "NoClock" } },
  } },
}
