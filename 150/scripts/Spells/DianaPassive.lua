-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Moonsilver Blade, the passive buff: +20% attack speed. The every-third-strike cleave is in CharScriptDiana. The 20% is the
-- champion's published passive (wiki, Diana's release text); the 150 record of DianaPassive holds no number for it.
-- The 150 DianaPassive script preloads Moonfall's precast effect (diana_e_precas.troy, _valkyrie for skin 1): it is created here as
-- the cast of DianaVortex starts.
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncStat, Params = { Stat = IncPercentAttackSpeedMod, TargetVar = "Owner", Delta = 0.2 } },
}
BuffOnSpellCastBuildingBlocks = {
  { Function = BBGetCastInfo, Params = { DestVar = "SpellName", Info = GetSpellName } },
  { Function = BBIf, Params = { Src1Var = "SpellName", Value2 = "dianavortex", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "DianaSkin" } },
    { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
    { Function = BBIf, Params = { Src1Var = "DianaSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "diana_e_precas_valkyrie.troy", BindObjectVar = "Owner", PosVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "diana_e_precas.troy", BindObjectVar = "Owner", PosVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
    } },
  } },
}
-- Moonsilver Blade's tooltip (the 150 client fills it from the script; Riot's 1.0.0.150/151 replays, Diana's own buff slot 0): @f1@ =
-- the cleave's base by level (20 to 290, CharScriptDiana's table), @f2@ = 0.6 ability power (Riot's series jumps by 24 for 40 ability
-- power, 12 for 20), @f3@ = the attack speed, 20. Without these writes the client shows 0.
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "CleaveBase", ValueVarTable = "CharVars", Index = 1 } },
  { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Owner", DestVar = "AbilityPower" } },
  { Function = BBMath, Params = { Src1Var = "AbilityPower", Src1Value = 0, Src2Value = 0.6, MathOp = MO_MULTIPLY, DestVar = "CleaveBonus" } },
  { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "CleaveBonus", Index = 2 } },
  { Function = BBSetBuffToolTipVar, Params = { Value = 20, Index = 3 } },
}
