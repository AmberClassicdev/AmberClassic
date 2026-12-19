-- Varus, Hail of Arrows (E), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- A marker is placed at the target point and the volley (VarusEMissile, extra slot 1, a homing missile with the data's fixed flight time)
-- flies to it. Where it lands, enemies within CastRadius take Effect1 + Coefficient * bonus attack damage physical damage and Blight
-- detonates. The ground stays corrupted for Effect3 seconds: enemies in it are slowed by Effect2 % and their healing is cut
-- (GrievousWound with Internal_50MS, the pair the 132 scripts use for Effect4 = 50 %), refreshed every 0.25 s while they stand in it
-- (the buff side of VarusEMissile, on the marker).
-- The ratio is 60 % of bonus attack damage: the wiki's patch history has it unchanged from the release until V11.22 (the data's
-- Coefficient, 1, is not what the tooltip shows: its figure is computed, @f1@).
SelfExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
        OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBSpawnMinion, Params = { Name = "TestCube", Skin = "TestCubeRender10Vision", AiScript = "idle.lua", PosVar = "TargetPos",
      Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = true, Invulnerable = true, MagicImmune = true,
      IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "Marker" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Duration", Effect = 3, LevelVar = "Level" } },
  { Function = BBMath, Params = { Src1Var = "Duration", Src1Value = 0, Src2Value = 1, DestVar = "Life", MathOp = MO_ADD } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Marker", AttackerVar = "Owner", BuffName = "ExpirationTimer", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "Life", BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = true } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Marker", PosVar = "TargetPos", EndPosVar = "TargetPos",
      OverrideCastPosition = false, SlotNumber = 1, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
      OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
      UpdateAutoAttackTimer = false } },
}
