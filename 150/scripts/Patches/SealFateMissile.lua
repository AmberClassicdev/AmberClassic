-- NOT RETAIL. SealFateMissile (1.0.0.132 script: the cards of Wild Cards, no hooks of its own). Riot's 1.0.0.150 server casts the three cards
-- from Twisted Fate himself (see WildCards.lua), so the hit the 1.0.0.132 script kept in the WildCards buff of its cube (BuffOnSpellHit) is
-- the card's own here: the same blocks, once per unit for the three cards (the SealFateMissile marker, 1 s), 60/110/160/210/260 (+65% AP)
-- magic damage by Wild Cards' rank. Kept on the card and not on a buff on Twisted Fate, whose other spells would carry it.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Append = {
    { Function = BBIfHasBuff, Params = { OwnerVar = "Target", AttackerVar = "Owner", BuffName = "SealFateMissile" } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "SealFateMissile", BuffAddType = BUFF_REPLACE_EXISTING,
          StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 1, BuffVarsTable = "NextBuffVars",
          TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
      { Function = BBBreakSpellShields, Params = { TargetVar = "Target" } },
      { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
          OwnerVar = "Owner", Function = GetSlotSpellLevel } },
      { Function = BBApplyDamage, Params = { AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Target", Damage = 0,
          DamageByLevel = { 60, 110, 160, 210, 260 }, DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1,
          SpellDamageRatio = 0.65, PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    } },
  } },
}
