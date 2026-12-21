-- Syndra, Scatter the Weak: a line of the wave at rank 5 (Syndra_E5_Missile) (see SyndraE.lua). NOT RETAIL: written for Amberline (150/scripts/README.md).
-- The first ray to reach an enemy strikes it (once a cast: SyndraEMissile): Syndra_E_hit, the damage, SyndraEMissile and SyndraEDebuff for
-- 2 s (Riot's 1.0.0.1501 traffic: both at the moment the wave reaches the unit, stun-type, hidden), and a knockback of 338 straight
-- away from Syndra at 1600/s (SyndraEBump; Riot's minions: 9 of 13 knockbacks 335 to 338 long). Choice: the knockback length does not
-- depend on where the unit stood (the shorter ones in the replay are not explained).
TargetExecuteBuildingBlocks = {
  -- The 1.0.0.150 record of the line names AffectFriends and the lines start on Syndra: only an enemy is struck (owner, 20 December 2026:
  -- "Syndra can push herself with her E"; the ability is described as hitting enemies).
  { Function = BBIf, Params = { Src1Var = "Attacker", Src2Var = "Target", CompareOp = CO_DIFFERENT_TEAM }, SubBlocks = {
    { Function = BBIfNotHasBuff, Params = { OwnerVar = "Target", CasterVar = "Attacker", BuffName = "SyndraEMissile" }, SubBlocks = {
      { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
      { Function = BBGetSlotSpellInfo, Params = { DestVar = "ELevel", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
          OwnerVar = "Attacker", Function = GetSlotSpellLevel } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "SyndraE", Effect = 1, LevelVar = "ELevel" } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "SyndraE", DataField = "Coefficient" } },
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", PosVar = "Target", EffectName = "Syndra_E_hit.troy", Flags = 0, EffectIDVar = "HitFx",
            TargetObjectVar = "Target", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
            FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false,
            FacesTarget = false } },
      -- A unit a pushed sphere already struck (SyndraEDebuff, SyndraEMarker.lua) takes no second damage (choice).
      { Function = BBIfNotHasBuff, Params = { OwnerVar = "Target", CasterVar = "Attacker", BuffName = "SyndraEDebuff" }, SubBlocks = {
        { Function = BBBreakSpellShields, Params = { TargetVar = "Target" } },
        { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Target", Damage = 0,
            DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
            SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
      } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "SyndraEMissile",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Stun, MaxStack = 1, NumberOfStacks = 1, Duration = 2,
          BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "SyndraEDebuff",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Stun, MaxStack = 1, NumberOfStacks = 1, Duration = 2,
          BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
      { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
        { Function = BBGetUnitPosition, Params = { UnitVar = "Attacker", PositionVar = "From" } },
        { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "At" } },
        { Function = BBDistanceBetweenPoints, Params = { DestVar = "Knock", Point1Var = "From", Point2Var = "At" } },
        { Function = BBMath, Params = { Src1Var = "Knock", Src1Value = 0, Src2Value = 338, DestVar = "Knock", MathOp = MO_ADD } },
        { Function = BBGetOffsetAngle, Params = { UnitVar = "Attacker", OffsetPointVar = "Target", OutputAngleVar = "Angle" } },
        { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Attacker", Distance = 0, DistanceVar = "Knock", OffsetAngle = 0,
            OffsetAngleVar = "Angle", PositionVar = "Destination", PositionVarTable = "NextBuffVars" } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "SyndraEBump",
            BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Stun, MaxStack = 1, NumberOfStacks = 1, Duration = 0.25,
            BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
      } },
    } },
  } },
}
