-- Zyra, Grasping Roots (E), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- A line of vines (the spell's own missile) that deals Effect1 + Coefficient * AP magic damage to each enemy it passes and roots it for
-- Effect5 seconds (ZyraGraspingRootsHold). A seed within CastRadius of the line becomes a Vine Lasher (ZyraGraspingPlant) as it passes.
-- Skin: where the 1.0.0.150 client has a "_hellvine" effect of the same name, Wildfire Zyra (skin 1 of the character file) gets it.
-- The vines: the record's missile is Zyra_Dummy_Controller.troy, an empty effect, so the client draws no line of its own. What the
-- player sees is Zyra_E_sequence_impact (a vine mesh, zyra_E_vines_v2, the effect the 1.0.0.150 stub preloads) set on the ground along
-- the line, not bound to a unit. Riot's 1.0.0.150/152 servers (208 casts in the replays: 14aa14e8, 73f62efa, f71e8496 ...) send six of
-- them per cast, 140 units apart, 227, 367, 507, 647, 787 and 927 units from Zyra, from her outward to the end of the line, each turned
-- along the cast direction; the first in the frame the cast ends (0.26 s after her CastSpellAns) and then one every 0.124 s (0.092-0.137 s
-- on the 30 Hz tick). (The replays' CastSpellAns start/end fields had been read the wrong way round in an earlier version, which put the
-- vines from the far end back toward her; the project owner said the real order is outward.) They are not set by the missile's updates
-- (those come every 0.106 s at its 1325 speed) but by ZyraGraspingRootsVines, a hidden buff on Zyra that sets one per 0.1236 s. Riot's
-- 4.14 traffic (RiotZed claim kit.zyra.e-traffic) says eight outward from the launch point; the 150 replays show six, so six it is,
-- and the replays win.
-- Their height: Riot sets each vine where its line missile is, above the straight line from Zyra's feet to the ground at the end of the range
-- (1150): 85.4, 83.9, 82.0, 79.7, 76.7 and 72.7 units over it, first to last (medians of the 290 casts of the five replays with a Zyra,
-- f71e8496 of 1.0.0.150 and 73f62efa, aaa4bb8d, 1c64bd3e, 47c2e45f of 1.0.0.152; 80 % of them within 1.5 units on flat ground). On the ground, the vine
-- mesh was drawn too low.
-- Zyra herself is held in place for 0.3 s from the START of the cast (the shipped Root, CharScriptZyra's CharOnSpellCast), not from its end.
SelfExecuteBuildingBlocks = {
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 5000, OffsetAngle = 0, PositionVar = "Ahead" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RootsAhead", SrcVar = "Ahead" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "Launch" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RootsLast", SrcVar = "Launch" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "ZyraSkin" } },
  -- Where the five later vines go, from where she stands as the cast ends (she may walk off before they are set).
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 367, OffsetAngle = 0, LineLength150 = 1150, LineHeight150 = 83.9, PositionVar = "Vine1" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RootsVine1", SrcVar = "Vine1" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 507, OffsetAngle = 0, LineLength150 = 1150, LineHeight150 = 82.0, PositionVar = "Vine2" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RootsVine2", SrcVar = "Vine2" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 647, OffsetAngle = 0, LineLength150 = 1150, LineHeight150 = 79.7, PositionVar = "Vine3" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RootsVine3", SrcVar = "Vine3" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 787, OffsetAngle = 0, LineLength150 = 1150, LineHeight150 = 76.7, PositionVar = "Vine4" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RootsVine4", SrcVar = "Vine4" } },
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 927, OffsetAngle = 0, LineLength150 = 1150, LineHeight150 = 72.7, PositionVar = "Vine5" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RootsVine5", SrcVar = "Vine5" } },
  -- The first vine is set in the frame the cast ends, nearest to her.
  { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 227, OffsetAngle = 0, LineLength150 = 1150, LineHeight150 = 85.4, PositionVar = "Vine0" } },
  { Function = BBIf, Params = { Src1Var = "ZyraSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_E_sequence_impact_hellvine.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing",
        PosVar = "Vine0", OrientTowardsVar = "Ahead", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
        FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = true,
        UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { EffectName = "Zyra_E_sequence_impact.troy", BindObjectVar = "Nothing", TargetObjectVar = "Nothing",
        PosVar = "Vine0", OrientTowardsVar = "Ahead", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
        FOWVisibilityRadius = 10, SpecificTeamOnly = TEAM_UNKNOWN, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = true,
        UseSpecificUnit = false, SpecificUnitOnlyVar = "Nothing" } },
  } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RootsNext", SrcValue = 1 } },
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RootsStart", SrcVar = "Now" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ZyraGraspingRootsVines",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 1,
      BuffVarsTable = "NextBuffVars", TickRate = 0.03, CanMitigateDuration = false, IsHiddenOnClient = true } },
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
        BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Net, MaxStack = 1, NumberOfStacks = 1, Duration = 0,
        DurationVar = "Root", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = true, IsHiddenOnClient = false } },
  } },
}
SpellOnMissileUpdateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Zyra", SrcVar = "Attacker" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Zyra", DestVar = "TeamID" } },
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
