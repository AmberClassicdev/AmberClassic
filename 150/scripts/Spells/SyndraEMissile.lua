-- Syndra, Scatter the Weak: a pushed Dark Sphere's path (see SyndraE.lua). NOT RETAIL: written for Amberline.
TargetExecuteBuildingBlocks = {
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
    { Function = BBGetSpellEffect, Params = { DestVar = "Stun", SpellName = "SyndraE", Effect = 2, LevelVar = "ELevel" } },
    { Function = BBApplyStun, Params = { AttackerVar = "Attacker", TargetVar = "Target", Duration = 0, DurationVar = "Stun" } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "SyndraEImmunity",
        BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 1,
        BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
  } },
}
