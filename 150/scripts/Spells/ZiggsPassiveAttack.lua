-- Ziggs, Short Fuse: the empowered attack (see CharScriptZiggs.lua). NOT RETAIL: written for Amberline.
-- A basic attack (total attack damage, physical) plus 20 to 139 magic damage by Ziggs's level and 35 % of his ability power (V3.13 and V4.2
-- patch notes give the release's range and ratio). Reconstruction: the steps between level 1 and 18 are not in our sources; 7 per level,
-- linear, gives exactly 20 at level 1 and 139 at level 18. Then the fuse waits Effect1 seconds (ZiggsShortFuseCooldown).
TargetExecuteBuildingBlocks = {
  -- ZiggsPassive_tar: the hit effect the 1.0.0.150 stub preloads.
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "ZiggsPassive_tar.troy", Flags = 0, EffectIDVar = "HitFx",
      TargetObjectVar = "Target", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBGetTotalAttackDamage, Params = { TargetVar = "Owner", DestVar = "TotalAD" } },
  { Function = BBApplyDamage, Params = { TargetVar = "Target", AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", Damage = 0,
      DamageVar = "TotalAD", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_ATTACK, PercentOfAttack = 1, SpellDamageRatio = 0,
      PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "HeroLevel" } },
  { Function = BBMath, Params = { Src1Var = "HeroLevel", Src1Value = 0, Src2Value = 7, DestVar = "Bonus", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "Bonus", Src1Value = 0, Src2Value = 13, DestVar = "Bonus", MathOp = MO_ADD } },
  { Function = BBApplyDamage, Params = { TargetVar = "Target", AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", Damage = 0,
      DamageVar = "Bonus", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_PROC, PercentOfAttack = 1, SpellDamageRatio = 0.35,
      PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ZiggsShortFuse" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Wait", SpellName = "ZiggsPassiveAttack", Effect = 1, Level = 1 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ZiggsShortFuseCooldown",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0,
      DurationVar = "Wait", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
}
