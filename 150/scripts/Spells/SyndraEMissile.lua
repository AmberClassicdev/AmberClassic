-- Syndra, Scatter the Weak: the wave's missiles, and a pushed Dark Sphere's path (see SyndraE.lua). NOT RETAIL: written for Amberline.
-- The fan from Syndra is drawn with this missile and does nothing by itself; the same missile flies with each pushed sphere. A unit it
-- meets is stunned only while a pushed sphere (SyndraEMarker) is within 150 of it. Syndra_E_impact marks the unit (the stub preloads it).
TargetExecuteBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Struck", SrcValue = 0 } },
  { Function = BBForNClosestUnitsInTargetArea, Params = { AttackerVar = "Attacker", CenterVar = "Target", Range = 150,
      Flags = "AffectFriends AffectMinions AffectUntargetable ", IteratorVar = "Sphere", MaximumUnitsToPick = 1, BuffNameFilter = "SyndraEMarker",
      InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Struck", SrcValue = 1 } },
  } },
  { Function = BBIf, Params = { Src1Var = "Struck", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBIfNotHasBuff, Params = { OwnerVar = "Target", CasterVar = "Attacker", BuffName = "SyndraEImmunity" }, SubBlocks = {
      { Function = BBGetSlotSpellInfo, Params = { DestVar = "ELevel", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
          OwnerVar = "Attacker", Function = GetSlotSpellLevel } },
      { Function = BBIfNotHasBuff, Params = { OwnerVar = "Target", CasterVar = "Attacker", BuffName = "SyndraEDebuff" }, SubBlocks = {
        { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "SyndraE", Effect = 1, LevelVar = "ELevel" } },
        { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "SyndraE", DataField = "Coefficient" } },
        { Function = BBBreakSpellShields, Params = { TargetVar = "Target" } },
        { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Target", Damage = 0,
            DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
            SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
      } },
      { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "Syndra_E_impact.troy", Flags = 0, EffectIDVar = "ImpactFx",
          TargetObjectVar = "Target", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
          FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false,
          FacesTarget = false } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Stun", SpellName = "SyndraE", Effect = 2, LevelVar = "ELevel" } },
      { Function = BBApplyStun, Params = { AttackerVar = "Attacker", TargetVar = "Target", Duration = 0, DurationVar = "Stun" } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "SyndraEImmunity",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 1,
          BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
    } },
  } },
}
