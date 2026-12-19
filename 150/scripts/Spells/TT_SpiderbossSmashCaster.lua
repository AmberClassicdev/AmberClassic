-- NOT RETAIL. The slam of Vilemaw's Smash (BuffName TTSpiderbossSmash, AutoBuffActivateEffect PropelGeyser.troy at root, the stub's; 1.0.0.150,
-- the new Twisted Treeline), on the TestCube placemarker TT_SpiderbossSmashSequence spawns; the buff's attacker is Vilemaw. As the Baron's
-- PropelSpellCaster (1.0.0.132), the marker is hidden and untargetable, and when the warning ends the ground breaks (tt_spider_hit_ground.troy,
-- preloaded by the stub): every enemy unit within the radius takes Vilemaw's attack damage as physical area damage and fifteen stacks of
-- Corrosion ("his short ranged AoE slam attacks will apply 15 stacks", LoL wiki, page Vilemaw, revision of 19 October 2012), then the marker is
-- removed (PropelSpellCaster's 9999 internal damage). Reconstruction: the radius is the Propel geyser's (Propel.inibin CastRadius), the damage
-- one attack's; the records hold neither.
-- Corrosion (TT_SpiderbossAttackDebuff): "Being hit by its melee basic attacks will apply one stack, while his long ranged attacks apply 4 stacks
-- and his short ranged AoE slam attacks will apply 15 stacks"; "The debuff caps at 60 stacks" (LoL wiki, page Vilemaw, revisions of 19 and
-- 29 October 2012). Reconstruction: the stacks last 10 seconds, renewed by each hit (no source gives the duration).
OnBuffActivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetNoRender } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetGhosted } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetTargetable } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetSuppressCallForHelp } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetIgnoreCallForHelp } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCallForHelpSuppresser } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Attacker", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Vilemaw", SrcVar = "Attacker" } },
    { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "SlamPos" } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "tt_spider_hit_ground.troy", BindObjectVar = "Owner", PosVar = "SlamPos", TargetObjectVar = "Owner",
        BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true,
        FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Radius", SpellName = "Propel", DataField = "CastRadius" } },
    { Function = BBGetTotalAttackDamage, Params = { TargetVar = "Vilemaw", DestVar = "Damage" } },
    { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Vilemaw", CenterVar = "SlamPos", Range = 0, RangeVar = "Radius",
        Flags = "AffectEnemies AffectMinions AffectHeroes ", IteratorVar = "Unit" }, SubBlocks = {
      { Function = BBApplyDamage, Params = { AttackerVar = "Vilemaw", CallForHelpAttackerVar = "Vilemaw", TargetVar = "Unit", Damage = 0, DamageVar = "Damage",
          DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 1,
          IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Vilemaw", BuffName = "TT_SpiderbossAttackDebuff", BuffAddType = BUFF_STACKS_AND_RENEWS,
          StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 60, NumberOfStacks = 15, Duration = 10, BuffVarsTable = "NextBuffVars", TickRate = 0,
          CanMitigateDuration = false, IsHiddenOnClient = false } },
    } },
  } },
  { Function = BBApplyDamage, Params = { AttackerVar = "Owner", CallForHelpAttackerVar = "Attacker", TargetVar = "Owner", Damage = 9999, DamageType = TRUE_DAMAGE,
      SourceDamageType = DAMAGESOURCE_INTERNALRAW, PercentOfAttack = 1, SpellDamageRatio = 1, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false,
      IgnoreDamageCrit = false } },
}
