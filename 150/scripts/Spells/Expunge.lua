-- NOT RETAIL. Expunge (E) at 1.0.0.150, written for the 1.0.0.143 rework (patch notes 1.0.0.143, riftpatchnotes.com; wiki Twitch/Patch_history
-- V1.0.0.143 and V1.0.0.146; the 150 tooltip). Every enemy within 1200 that carries Twitch's Deadly Venom takes physical damage: Effect2 of the
-- player's 150 spell data, plus, per stack, Effect1 + the spell's Coefficient times ability power + 25% of bonus attack damage ("(+ 25% bonus
-- AD) per stack", notes 1.0.0.143). The stacks stay (V1.0.0.143 removed the cleanse). The 1.0.0.132 script dealt magic damage, with one
-- ability power ratio for the whole hit, and removed the stacks.
SelfExecuteBuildingBlocks = {
  {Function = BBGetTeamID, Params = {TargetVar = "Owner", DestVar = "TeamID"}},
  {Function = BBGetSpellEffect, Params = {DestVar = "PerStack", Effect = 1}},
  {Function = BBGetSpellEffect, Params = {DestVar = "BaseDamage", Effect = 2}},
  {Function = BBGetSpellCoefficient, Params = {DestVar = "APRatio"}},
  {Function = BBGetStat, Params = {Stat = GetFlatMagicDamageMod, TargetVar = "Owner", DestVar = "AP"}},
  {Function = BBGetStat, Params = {Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "BonusAD"}},
  {Function = BBMath, Params = {Src1Var = "AP", Src2Var = "APRatio", Src1Value = 0, Src2Value = 0, DestVar = "APPart", MathOp = MO_MULTIPLY}},
  {Function = BBMath, Params = {Src1Var = "BonusAD", Src1Value = 0, Src2Value = 0.25, DestVar = "ADPart", MathOp = MO_MULTIPLY}},
  {Function = BBMath, Params = {Src1Var = "PerStack", Src2Var = "APPart", Src1Value = 0, Src2Value = 0, DestVar = "PerStack", MathOp = MO_ADD}},
  {Function = BBMath, Params = {Src1Var = "PerStack", Src2Var = "ADPart", Src1Value = 0, Src2Value = 0, DestVar = "PerStack", MathOp = MO_ADD}},
  {Function = BBForEachUnitInTargetArea, Params = {AttackerVar = "Owner", CenterVar = "Owner", Range = 1200,
    Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true}, SubBlocks = {
    {Function = BBIfHasBuff, Params = {OwnerVar = "Unit", AttackerVar = "Owner", BuffName = "DeadlyVenom"}, SubBlocks = {
      {Function = BBBreakSpellShields, Params = {TargetVar = "Unit"}},
      {Function = BBGetBuffCountFromAll, Params = {DestVar = "Count", TargetVar = "Unit", BuffName = "DeadlyVenom"}},
      {Function = BBMath, Params = {Src1Var = "Count", Src2Var = "PerStack", Src1Value = 0, Src2Value = 0, DestVar = "StackDamage", MathOp = MO_MULTIPLY}},
      {Function = BBMath, Params = {Src1Var = "BaseDamage", Src2Var = "StackDamage", Src1Value = 0, Src2Value = 0, DestVar = "TotalDamage", MathOp = MO_ADD}},
      {Function = BBApplyDamage, Params = {AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Unit", Damage = 0, DamageVar = "TotalDamage",
        DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0,
        IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Unit", EffectName = "Expunge_tar_02.troy", Flags = 0, EffectIDVar = "Hit",
        TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false}},
    }},
  }},
}
PreLoadBuildingBlocks = {
  {Function = BBPreloadSpell, Params = {Name = "deadlyvenom"}},
  {Function = BBPreloadParticle, Params = {Name = "expunge_tar_02.troy"}},
}
