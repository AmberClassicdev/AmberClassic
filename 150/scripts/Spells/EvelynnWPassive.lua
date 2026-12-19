-- NOT RETAIL. Dark Frenzy's passive, 1.0.0.150 (kit remade in 1.0.0.143). Each of Evelynn's spells that hits an enemy champion adds one
-- stack (Hate Spike, Ravage, Agony's Embrace: see their files), up to EvelynnW Effect5 stacks, each lasting EvelynnW Effect2 seconds and
-- renewing the others. Each stack is EvelynnW Effect1 flat movement speed at her current W rank.
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "WLevel", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
    OwnerVar = "Owner", Function = GetSlotSpellLevel}},
  {Function = BBGetSpellEffect, Params = {DestVar = "Speed", Effect = 1, SpellName = "EvelynnW", LevelVar = "WLevel"}},
  {Function = BBIncStat, Params = {Stat = IncFlatMovementSpeedMod, TargetVar = "Owner", DeltaVar = "Speed", Delta = 0}},
}
