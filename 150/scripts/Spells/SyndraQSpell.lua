-- Syndra, Dark Sphere: the sphere landing, and the sphere itself (see SyndraQ.lua). NOT RETAIL: written for Amberline.
-- The sphere is a SyndraSphere minion of Syndra's team that nothing can target; this script is also its buff, which ends its life (a
-- spell that uses the sphere ends the buff). Spheres are found by this buff (AffectUntargetable, BuffNameFilter SyndraQSpell).
TargetExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "QLevel", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Attacker", Function = GetSlotSpellLevel } },
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "LandPos" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Radius", SpellName = "SyndraQ", DataField = "CastRadius" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "SyndraQ", DataField = "Coefficient" } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Attacker", CenterVar = "LandPos", Range = 0, RangeVar = "Radius",
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "SyndraQ", Effect = 1, LevelVar = "QLevel" } },
    { Function = BBSetVarInTable, Params = { DestVar = "Hit", SrcVar = "Ratio" } },
    { Function = BBIf, Params = { Src1Var = "QLevel", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Unit", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
        { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Value = 1.15, DestVar = "Damage", MathOp = MO_MULTIPLY } },
        { Function = BBMath, Params = { Src1Var = "Hit", Src1Value = 0, Src2Value = 1.15, DestVar = "Hit", MathOp = MO_MULTIPLY } },
      } },
    } },
    { Function = BBBreakSpellShields, Params = { TargetVar = "Unit" } },
    { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Unit", Damage = 0,
        DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
        SpellDamageRatioVar = "Hit", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  } },
  { Function = BBSpawnMinion, Params = { Name = "Dark Sphere", Skin = "SyndraSphere", AiScript = "idle.lua", PosVar = "LandPos",
      Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = true, Invulnerable = true, MagicImmune = true,
      IgnoreCollision = true, Placemarker = false, VisibilitySize = 0, DestVar = "Sphere", GoldRedirectTargetVar = "Attacker" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Life", SpellName = "SyndraQ", Effect = 2 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Sphere", AttackerVar = "Attacker", BuffName = "SyndraQSpell",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0,
      DurationVar = "Life", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
}
OnBuffActivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetTargetable } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetGhosted } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetTargetable } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetGhosted } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetTargetable } },
  { Function = BBApplyDamage, Params = { AttackerVar = "Owner", TargetVar = "Owner", Damage = 9999, DamageType = TRUE_DAMAGE,
      SourceDamageType = DAMAGESOURCE_INTERNALRAW, PercentOfAttack = 1, SpellDamageRatio = 1 } },
}
