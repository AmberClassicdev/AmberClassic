-- Lulu, Whimsy (W), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- On an ally (or herself): for Effect5 seconds, Effect1 % movement speed and Effect2 ability power (LuluWBuff). On an enemy: a bolt
-- (LuluWTwo, Data*ExtraSpell6: extra slot 5) that turns the target into a critter for Effect3 seconds: it cannot attack or cast and loses
-- Effect4 movement speed. Coefficient (0.6) is not used: no source of the time says what it scaled.
-- The cast's sound is lulu_w_cast_ally-audio.troy or lulu_w_cast_enemy-audio.troy on Lulu (preloaded by the 150 file; RiotZed's 4.17 kit
-- binds them to her).
-- The LuluW record is an instant cast (SpellData Flags bit 2): the client does not play its AnimationName (Spell2) by itself, so the
-- script plays it at the cast, unlocked and blended (Riot's own 1.0.0.150/151 replays: PlayAnimation of the record's clip in the CastSpellAns's frame; RiotZed 4.17 traffic too).
TargetExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBIf, Params = { Src1Var = "Owner", Src2Var = "Target", CompareOp = CO_SAME_TEAM }, SubBlocks = {
    -- On an ally only: the clip, and the blended unlock on her pass at least half a second later (Riot's 1.0.0.150/151 servers: 0x28 0.52 to
    -- 0.76 s after the cast, 120 of 126). On an enemy LuluWTwo's own windup draws the clip on the client and neither is sent (62 of 62).
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell2", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = true, Lock = false } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "UnlockAnimation", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0.5, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "lulu_w_cast_ally-audio.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN,
        SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false,
        UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Sound" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Speed", Effect = 1, LevelVar = "Level" } },
    { Function = BBMath, Params = { Src1Var = "Speed", Src1Value = 0, Src2Value = 0.01, DestVar = "Speed", DestVarTable = "NextBuffVars",
        MathOp = MO_MULTIPLY } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Power", DestVarTable = "NextBuffVars", Effect = 2, LevelVar = "Level" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Duration", Effect = 5, LevelVar = "Level" } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "LuluWBuff", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "Duration",
        BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "lulu_w_cast_enemy-audio.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN,
        SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false,
        UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "Sound" } },
    -- LuluWTwo keeps its own 0.242 s windup: Riot's cast answer carries the forced-casting flag (0x04, 62 of 62 in the 1.0.0.151 replays) and the
    -- polymorph lands 0.26 s + distance / 2000 after the press. Fired without its windup it landed a quarter second early.
    { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "TargetPos" } },
    { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Target", PosVar = "TargetPos", EndPosVar = "TargetPos",
        OverrideCastPosition = false, SlotNumber = 5, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
        OverrideCoolDownCheck = true, FireWithoutCasting = false, UseAutoAttackSpell = false, ForceCastingOrChannelling = true,
        UpdateAutoAttackTimer = false } },
  } },
}
