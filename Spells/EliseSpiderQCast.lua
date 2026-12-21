-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only). The descriptions follow the English tooltips of the 150 client era (fontconfig_en_US 0.0.0.112).
-- Venomous Bite: Elise lunges at the target from the cast's start (EliseSpiderQ, started by CharScriptElise's CharOnSpellCast: a dash at 1200
-- that stops 65 short, the speed and stop of the RiotZed 4.17 kit (git.riotzed.com/RiotZed/server-public, MIT)); at the execute she bites it for Effect1 (50-230) magic damage plus 8% (+ Coefficient (0.02) % per ability power) of its missing health, the
-- percentage part at most Effect2 (60-300) against monsters. The 8% is the tooltip's text. Her spiderlings leap with her (the 4.17 kit's
-- behaviour).
-- Not while Rappel (EliseSpiderE) holds her: in Riot's 150/151 replays no spell of hers but the descent is cast during any of 50 Rappels
-- (RiotZed 4.17 blocks them the same way). Without it a Human Form cast in Rappel left the spider E in her human book.
CanCastBuildingBlocks = {
  { Function = BBSetReturnValue, Params = { SrcValue = true } },
  { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Nothing", BuffName = "EliseSpiderE" }, SubBlocks = {
    { Function = BBSetReturnValue, Params = { SrcValue = false } },
  }},
}
TargetExecuteBuildingBlocks = {
  -- 1.0.0.150: Riot's server turned the caster here (0x4D in the cast's frame, 251 of 251 of the 150/151 replays).
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "Target" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", Effect = 1 } },
  { Function = BBGetSpellCoefficient, Params = { DestVar = "Ratio", Coefficient = 1 } },
  { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Owner", DestVar = "AbilityPower" } },
  { Function = BBMath, Params = { Src1Var = "AbilityPower", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Percent" } },
  { Function = BBMath, Params = { Src1Var = "Percent", Src1Value = 0, Src2Value = 8, MathOp = MO_ADD, DestVar = "Percent" } },
  { Function = BBMath, Params = { Src1Var = "Percent", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVar = "Percent" } },
  { Function = BBGetPAROrHealth, Params = { DestVar = "Health", OwnerVar = "Target", Function = GetHealth, PARType = PAR_MANA } },
  { Function = BBGetPAROrHealth, Params = { DestVar = "MaxHealth", OwnerVar = "Target", Function = GetMaxHealth, PARType = PAR_MANA } },
  { Function = BBMath, Params = { Src1Var = "MaxHealth", Src1Value = 0, Src2Var = "Health", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Missing" } },
  { Function = BBMath, Params = { Src1Var = "Missing", Src1Value = 0, Src2Var = "Percent", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Bonus" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Target", DestVar = "TargetTeam" } },
  { Function = BBIf, Params = { Src1Var = "TargetTeam", Value2 = TEAM_NEUTRAL, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "MonsterCap", Effect = 2 } },
    { Function = BBMath, Params = { Src1Var = "Bonus", Src1Value = 0, Src2Var = "MonsterCap", Src2Value = 0, MathOp = MO_MIN, DestVar = "Bonus" } },
  } },
  { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Var = "Bonus", Src2Value = 0, MathOp = MO_ADD, DestVar = "Damage" } },
  { Function = BBBreakSpellShields, Params = { TargetVar = "Target" } },
  { Function = BBApplyDamage, Params = { TargetVar = "Target", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 0, DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_spider_Q_tar.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "C_BUFFBONE_GLB_CENTER_LOC", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Fx", EffectIDVarTable = "NextBuffVars" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "EliseSpiderQFx", IsHiddenOnClient = true, BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 0.17, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
}
