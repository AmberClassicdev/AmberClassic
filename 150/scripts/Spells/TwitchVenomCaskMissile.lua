-- NOT RETAIL. Venom Cask's landing (1.0.0.150). The cask hits the marker TwitchVenomCask left at the point; every enemy within the
-- TwitchVenomCask cast radius takes two stacks of Deadly Venom (the 1.0.0.132 DeadlyVenom and DeadlyVenom_Internal buffs, added as
-- CharScriptTwitch's attacks add them, with the same per-level damage from CharVars) and TwitchVenomCaskDebuff: TwitchVenomCask Effect2
-- percent slow for Effect3 seconds (two stacks: the wiki's description of Venom Cask; the 150 data's Effect1 is 2).
local Venom = {Function = BBSpellBuffAdd, Params = {TargetVar = "Unit", AttackerVar = "Owner", BuffName = "DeadlyVenom", BuffAddType = BUFF_STACKS_AND_RENEWS,
  StacksExclusive = true, BuffType = BUFF_Poison, MaxStack = 6, NumberOfStacks = 1, Duration = 6.1, BuffVarsTable = "NextBuffVars", TickRate = 0,
  CanMitigateDuration = false}}
TargetExecuteBuildingBlocks = {
  {Function = BBGetSpellEffect, Params = {DestVar = "Radius", DataField = "CastRadius", SpellName = "TwitchVenomCask"}},
  {Function = BBGetSpellEffect, Params = {DestVar = "SlowPercent", Effect = 2, SpellName = "TwitchVenomCask"}},
  {Function = BBMath, Params = {Src1Var = "SlowPercent", Src1Value = 0, Src2Value = -100, DestVar = "MoveSpeedMod", MathOp = MO_DIVIDE}},
  {Function = BBGetSpellEffect, Params = {DestVar = "SlowDuration", Effect = 3, SpellName = "TwitchVenomCask"}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Target", EffectName = "twitch_venom_splash_tar.troy", Flags = 0, EffectIDVar = "Splash",
    TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
    FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  {Function = BBForEachUnitInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "Target", Range = 0, RangeVar = "Radius",
    Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true}, SubBlocks = {
    Venom,
    Venom,
    {Function = BBSetVarInTable, Params = {DestVar = "DamageAmount", DestVarTable = "NextBuffVars", SrcVar = "DamageAmount", SrcVarTable = "CharVars"}},
    {Function = BBSetVarInTable, Params = {DestVar = "LastCount", DestVarTable = "NextBuffVars", SrcValue = 1}},
    {Function = BBSpellBuffAdd, Params = {TargetVar = "Unit", AttackerVar = "Owner", BuffName = "DeadlyVenom_Internal", BuffAddType = BUFF_RENEW_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 6.1, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false}},
    {Function = BBSetVarInTable, Params = {DestVar = "MoveSpeedMod", DestVarTable = "NextBuffVars", SrcVar = "MoveSpeedMod"}},
    {Function = BBSpellBuffAdd, Params = {TargetVar = "Unit", AttackerVar = "Owner", BuffName = "TwitchVenomCaskDebuff", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Slow, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "SlowDuration",
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false}},
  }},
}
