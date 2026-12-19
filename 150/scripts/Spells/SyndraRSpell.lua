-- Syndra, Unleashed Power: one sphere reaching its target (see SyndraR.lua). NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Effect1 + Coefficient * AP magic damage, Syndra_RHit on the target (the 1.0.0.150 stub preloads it), then the sphere drops to a point
-- beside the target (SyndraRBounce, Data*ExtraSpell5: extra slot 4, to a placemarker as Dark Sphere does) and lies there as a Dark Sphere.
-- Choice: a point 100 to 200 from the target, drawn at random (RiotZed 4.17 uses a fixed table of offsets of about that size).
TargetExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "RLevel", SpellSlotValue = 3, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Attacker", Function = GetSlotSpellLevel } },
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "SyndraR", Effect = 1, LevelVar = "RLevel" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "SyndraR", DataField = "Coefficient" } },
  { Function = BBBreakSpellShields, Params = { TargetVar = "Target" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "Syndra_RHit.troy", Flags = 0, EffectIDVar = "HitFx",
      TargetObjectVar = "Target", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false,
      FacesTarget = false } },
  { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Target", Damage = 0,
      DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0,
      SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "HitPos" } },
  { Function = BBGetRandomPointInAreaUnit, Params = { TargetVar = "Target", Radius = 200, InnerRadius = 100, ResultVar = "DropPos" } },
  { Function = BBSpawnMinion, Params = { Name = "k", Skin = "TestCubeRender10Vision", AiScript = "idle.lua", PosVar = "DropPos",
      Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = false, Invulnerable = true, MagicImmune = true,
      IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "Landing", GoldRedirectTargetVar = "Attacker" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Landing", AttackerVar = "Attacker", BuffName = "ExpirationTimer",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 3,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSpellCast, Params = { CasterVar = "Attacker", TargetVar = "Landing", PosVar = "DropPos", EndPosVar = "DropPos",
      OverrideCastPosition = true, OverrideCastPosVar = "HitPos", SlotNumber = 4, SlotType = ExtraSlots, OverrideForceLevel = 1,
      OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
      UpdateAutoAttackTimer = false } },
}
