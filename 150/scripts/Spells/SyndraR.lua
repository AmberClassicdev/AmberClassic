-- Syndra, Unleashed Power (R), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Syndra fires the three spheres that orbit her, then every Dark Sphere within CastRadius of her (seven shots at most), at an enemy
-- champion: each is a SyndraRSpell missile (Data*ExtraSpell4, Syndra_R_Missile) that deals Effect1 + Coefficient * AP magic damage and
-- then drops beside the target as a Dark Sphere (SyndraRBounce, Data*ExtraSpell5): "All Dark Spheres remain on the ground for 6 seconds
-- after Unleashed Power is used" (LoL Wikia, Syndra, revision of 2012-09-30). The shots are fired one by one by SyndraRWillFire on her.
-- Reconstruction (RiotZed 4.17, MIT, read for the sequence): the clip Spell4_cast at the cast; her own three leave from 200 behind her
-- (240, 180 and 120 degrees from her aim, in that order: the order of Riot's SyndraRSpread1-3), then the ground spheres from where they lie, one shot every 0.13 s.
-- Riot's 1.0.0.150/1501 traffic (CN replay ac137bec): the three fly out as SyndraRSpread missiles at the cast, the first shot leaves at 0.25 s.
-- Not done: rank 3's longer reach.
TargetExecuteBuildingBlocks = {
  -- 1.0.0.150: Riot's server turned the caster here (0x4D in the cast's frame, 10 of 10 of the 150/151 replays).
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "Target" } },
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "RLevel", SpellSlotValue = 3, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBPlayAnimation, Params = { AnimationName = "Spell4_cast", TargetVar = "Owner", ScaleTime = 0, Loop = false, Blend = false, Lock = false } },
  -- The three orbiting spheres fly out to 200 behind her first (Riot 1.0.0.150/1501 traffic: SyndraRSpread1, 2, 3 at the cast, 60 degrees
  -- apart, 200 long at 800/s; SyndraRSpread15/25/35 when Dark Sphere is at rank 5). They are in no extra slot of the character, so they are
  -- named one after the other into the free extra slot 10 (BBSetSpell; slots 8 and 9 are Scatter the Weak's), each aimed at a placemarker on its landing point. The first shot leaves when they land
  -- (SyndraRWillFire, 0.25 s).
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "QLevel", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 200, OffsetAngle = 240, PositionVar = "SpreadPos" } },
  { Function = BBSpawnMinion, Params = { Name = "k", Skin = "TestCubeRender10Vision", AiScript = "idle.lua", PosVar = "SpreadPos",
      Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = false, Invulnerable = true, MagicImmune = true,
      IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "SpreadEnd", GoldRedirectTargetVar = "Attacker" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "SpreadEnd", AttackerVar = "Owner", BuffName = "ExpirationTimer",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 1,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBIf, Params = { Src1Var = "QLevel", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSetSpell, Params = { SlotNumber = 9, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "SyndraRSpread15", TargetVar = "Owner" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSetSpell, Params = { SlotNumber = 9, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "SyndraRSpread1", TargetVar = "Owner" } },
  } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "SpreadEnd", PosVar = "SpreadPos", EndPosVar = "SpreadPos",
      OverrideCastPosition = false, SlotNumber = 9, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "RLevel",
      OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
      UpdateAutoAttackTimer = false } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 200, OffsetAngle = 180, PositionVar = "SpreadPos" } },
  { Function = BBSpawnMinion, Params = { Name = "k", Skin = "TestCubeRender10Vision", AiScript = "idle.lua", PosVar = "SpreadPos",
      Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = false, Invulnerable = true, MagicImmune = true,
      IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "SpreadEnd", GoldRedirectTargetVar = "Attacker" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "SpreadEnd", AttackerVar = "Owner", BuffName = "ExpirationTimer",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 1,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBIf, Params = { Src1Var = "QLevel", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSetSpell, Params = { SlotNumber = 9, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "SyndraRSpread25", TargetVar = "Owner" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSetSpell, Params = { SlotNumber = 9, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "SyndraRSpread2", TargetVar = "Owner" } },
  } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "SpreadEnd", PosVar = "SpreadPos", EndPosVar = "SpreadPos",
      OverrideCastPosition = false, SlotNumber = 9, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "RLevel",
      OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
      UpdateAutoAttackTimer = false } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 200, OffsetAngle = 120, PositionVar = "SpreadPos" } },
  { Function = BBSpawnMinion, Params = { Name = "k", Skin = "TestCubeRender10Vision", AiScript = "idle.lua", PosVar = "SpreadPos",
      Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = false, Invulnerable = true, MagicImmune = true,
      IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "SpreadEnd", GoldRedirectTargetVar = "Attacker" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "SpreadEnd", AttackerVar = "Owner", BuffName = "ExpirationTimer",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 1,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBIf, Params = { Src1Var = "QLevel", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSetSpell, Params = { SlotNumber = 9, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "SyndraRSpread35", TargetVar = "Owner" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSetSpell, Params = { SlotNumber = 9, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "SyndraRSpread3", TargetVar = "Owner" } },
  } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "SpreadEnd", PosVar = "SpreadPos", EndPosVar = "SpreadPos",
      OverrideCastPosition = false, SlotNumber = 9, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "RLevel",
      OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
      UpdateAutoAttackTimer = false } },
  { Function = BBSetVarInTable, Params = { DestVar = "Victim", DestVarTable = "NextBuffVars", SrcVar = "Target" } },
  { Function = BBSetVarInTable, Params = { DestVar = "RLevel", DestVarTable = "NextBuffVars", SrcVar = "RLevel" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Fired", DestVarTable = "NextBuffVars", SrcValue = 0 } },
  -- Her three orbiting spheres are the first shots: the orbit is taken away and SyndraRTimer shows it again.
  -- Choice: after 2 s (when the spheres come back is not known).
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SyndraOrbit1", EffectIDVarTable = "CharVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SyndraOrbit1b", EffectIDVarTable = "CharVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SyndraOrbit2", EffectIDVarTable = "CharVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SyndraOrbit2b", EffectIDVarTable = "CharVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SyndraOrbit3", EffectIDVarTable = "CharVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SyndraOrbit3b", EffectIDVarTable = "CharVars" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "SyndraRTimer", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 2, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "SyndraRWillFire",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 3,
      BuffVarsTable = "NextBuffVars", TickRate = 0.03, CanMitigateDuration = false, IsHiddenOnClient = true } },
}
