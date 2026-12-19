-- Zyra, Grasping Roots (E), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- A line of vines (the spell's own missile) that deals Effect1 + Coefficient * AP magic damage to each enemy it passes and roots it for
-- Effect5 seconds (ZyraGraspingRootsHold). A seed within CastRadius of the line becomes a Vine Lasher (ZyraGraspingPlant) as it passes.
-- Skin: where the 1.0.0.150 client has a "_hellvine" effect of the same name, Wildfire Zyra (skin 1 of the character file) gets it.
TargetExecuteBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Attacker", Src2Var = "Target", CompareOp = CO_DIFFERENT_TEAM }, SubBlocks = {
    { Function = BBGetSlotSpellInfo, Params = { DestVar = "ELevel", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
        OwnerVar = "Attacker", Function = GetSlotSpellLevel } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "ZyraGraspingRoots", Effect = 1, LevelVar = "ELevel" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "ZyraGraspingRoots", DataField = "Coefficient" } },
    { Function = BBBreakSpellShields, Params = { TargetVar = "Target" } },
    { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
    { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "ZyraSkin" } },
    { Function = BBIf, Params = { Src1Var = "ZyraSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "Zyra_E_sequence_impact_hellvine.troy", Flags = 0, EffectIDVar = "HitFx",
          TargetObjectVar = "Target", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
            FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "Zyra_E_sequence_impact.troy", Flags = 0, EffectIDVar = "HitFx",
          TargetObjectVar = "Target", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
            FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
    } },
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
  { Function = BBGetSpellEffect, Params = { DestVar = "Reach", SpellName = "ZyraGraspingRoots", DataField = "CastRadius" } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Zyra", CenterVar = "MissilePosition", Range = 0, RangeVar = "Reach",
      Flags = "AffectFriends AffectMinions AffectUntargetable ", IteratorVar = "Seed", BuffNameFilter = "ZyraSeed", InclusiveBuffFilter = true },
      SubBlocks = {
    { Function = BBGetUnitPosition, Params = { UnitVar = "Seed", PositionVar = "SeedPos" } },
    { Function = BBSpellBuffRemove, Params = { TargetVar = "Seed", AttackerVar = "Zyra", BuffName = "ZyraSeed" } },
    { Function = BBGetTeamID, Params = { TargetVar = "Zyra", DestVar = "TeamID" } },
    { Function = BBSpawnMinion, Params = { Name = "ZyraGraspingPlant", Skin = "ZyraGraspingPlant", AiScript = "idle.lua", PosVar = "SeedPos", Team = TEAM_NEUTRAL,
        TeamVar = "TeamID", Stunned = false, Rooted = true, Silenced = false, Invulnerable = false, MagicImmune = false, IgnoreCollision = false,
        Placemarker = false, VisibilitySize = 0, DestVar = "Plant", GoldRedirectTargetVar = "Zyra" } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Plant", AttackerVar = "Zyra", BuffName = "ZyraGraspingPlant", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 10, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
}
