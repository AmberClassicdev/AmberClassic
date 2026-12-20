-- Zyra, Grasping Roots (E), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- A line of vines (the spell's own missile) that deals Effect1 + Coefficient * AP magic damage to each enemy it passes and roots it for
-- Effect5 seconds (ZyraGraspingRootsHold). A seed within CastRadius of the line becomes a Vine Lasher (ZyraGraspingPlant) as it passes.
-- Skin: where the 1.0.0.150 client has a "_hellvine" effect of the same name, Wildfire Zyra (skin 1 of the character file) gets it.
-- The vines: the record's missile is Zyra_Dummy_Controller.troy, an empty effect, so the client draws no line of its own. What the
-- player sees is Zyra_E_sequence_impact (a vine mesh, zyra_E_vines_v2, the effect the 1.0.0.150 stub preloads) set on the ground along
-- the line as it flies: at each SpellOnMissileUpdate (LuaOnMissileUpdateDistanceInterval 140 in the 150 record, 8 over the 1150 range)
-- one at the start of the 140 units just flown (0, 140, ... 980 from the launch), turned along the cast, not bound to a unit. Riot's 4.14
-- traffic in the RiotZed 4.17 kit (MIT, brain/claims/kit.zyra.e-traffic.md) shows eight positional Zyra_E_sequence_impact per cast, the
-- first at the launch point and the last about 960 out, and none on the units hit. Reconstruction: the 1.0.0.150 spacing (one per
-- 140-unit update, each at the start of its stretch) and the orientation are this script's choice; no 2012 source.
SelfExecuteBuildingBlocks = {
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 5000, OffsetAngle = 0, PositionVar = "Ahead" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RootsAhead", SrcVar = "Ahead" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "Launch" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RootsLast", SrcVar = "Launch" } },
}
TargetExecuteBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Attacker", Src2Var = "Target", CompareOp = CO_DIFFERENT_TEAM }, SubBlocks = {
    { Function = BBGetSlotSpellInfo, Params = { DestVar = "ELevel", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
        OwnerVar = "Attacker", Function = GetSlotSpellLevel } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "ZyraGraspingRoots", Effect = 1, LevelVar = "ELevel" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "ZyraGraspingRoots", DataField = "Coefficient" } },
    { Function = BBBreakSpellShields, Params = { TargetVar = "Target" } },
    { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Target", Damage = 0,
        DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0,
        SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Root", SpellName = "ZyraGraspingRoots", Effect = 5, LevelVar = "ELevel" } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "ZyraGraspingRootsHold",
        BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Snare, MaxStack = 1, NumberOfStacks = 1, Duration = 0,
        DurationVar = "Root", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = true, IsHiddenOnClient = false } },
  } },
}
SpellOnMissileUpdateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Zyra", SrcVar = "Attacker" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Zyra", DestVar = "TeamID" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Ahead", SrcVar = "RootsAhead", SrcVarTable = "CharVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "VinePos", SrcVar = "RootsLast", SrcVarTable = "CharVars" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RootsLast", SrcVar = "MissilePosition" } },
  { Function = BBGetSkinID, Params = { UnitVar = "Zyra", SkinIDVar = "ZyraSkin" } },
  { Function = BBIf, Params = { Src1Var = "ZyraSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_E_sequence_impact_hellvine.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing",
        PosVar = "VinePos", OrientTowardsVar = "Ahead", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
        FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false,
        UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_E_sequence_impact.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing",
        PosVar = "VinePos", OrientTowardsVar = "Ahead", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
        FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false,
        UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
  } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Reach", SpellName = "ZyraGraspingRoots", DataField = "CastRadius" } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Zyra", CenterVar = "MissilePosition", Range = 0, RangeVar = "Reach",
      Flags = "AffectFriends AffectMinions AffectUntargetable ", IteratorVar = "Seed", BuffNameFilter = "ZyraSeed", InclusiveBuffFilter = true },
      SubBlocks = {
    { Function = BBGetUnitPosition, Params = { UnitVar = "Seed", PositionVar = "SeedPos" } },
    { Function = BBSpellBuffRemove, Params = { TargetVar = "Seed", AttackerVar = "Zyra", BuffName = "ZyraSeed" } },
    { Function = BBSpawnMinion, Params = { Name = "ZyraGraspingPlant", Skin = "ZyraGraspingPlant", AiScript = "idle.lua", PosVar = "SeedPos", Team = TEAM_NEUTRAL,
        TeamVar = "TeamID", Stunned = false, Rooted = true, Silenced = false, Invulnerable = false, MagicImmune = false, IgnoreCollision = false,
        Placemarker = false, VisibilitySize = 0, DestVar = "Plant", GoldRedirectTargetVar = "Zyra" } },
    -- The plant comes up out of the seed: Riot's 1.0.0.152 server plays its "up" clip (no blend, unlocked, unscaled) in the frame it is made
    -- (replays 73f62efa and aaa4bb8d: 83 plants of 83).
    { Function = BBPlayAnimation, Params = { AnimationName = "up", ScaleTime = 0, TargetVar = "Plant", Loop = false, Blend = false, Lock = false } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Plant", AttackerVar = "Zyra", BuffName = "ZyraGraspingPlant", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 10, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
}
