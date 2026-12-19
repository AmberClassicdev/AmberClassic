-- NOT RETAIL. Mercury Hammer stance, 1.0.0.150. While Jayce holds the hammer he has JayceStanceGtH Effect4 armor and magic resist at his
-- Transform rank (150 tooltip), and each of his hits gives JayceStaticField Effect5 mana once Lightning Field is learned (150 tooltip:
-- "Gains Effect5 mana per strike while in Hammer Stance").
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "RLevel", SpellSlotValue = 3, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
    OwnerVar = "Owner", Function = GetSlotSpellLevel}},
  {Function = BBIf, Params = {Src1Var = "RLevel", Value2 = 0, CompareOp = CO_GREATER_THAN}, SubBlocks = {
    {Function = BBGetSpellEffect, Params = {DestVar = "Resist", Effect = 4, SpellName = "JayceStanceGtH", LevelVar = "RLevel"}},
    {Function = BBIncStat, Params = {Stat = IncFlatArmorMod, TargetVar = "Owner", DeltaVar = "Resist", Delta = 0}},
    {Function = BBIncStat, Params = {Stat = IncFlatSpellBlockMod, TargetVar = "Owner", DeltaVar = "Resist", Delta = 0}},
  }},
}
BuffOnHitUnitBuildingBlocks = {
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "WLevel", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
    OwnerVar = "Owner", Function = GetSlotSpellLevel}},
  {Function = BBIf, Params = {Src1Var = "WLevel", Value2 = 0, CompareOp = CO_GREATER_THAN}, SubBlocks = {
    {Function = BBGetSpellEffect, Params = {DestVar = "Mana", Effect = 5, SpellName = "JayceStaticField", LevelVar = "WLevel"}},
    {Function = BBIncPAR, Params = {TargetVar = "Owner", Delta = 0, PARType = PAR_MANA, DeltaVar = "Mana"}},
  }},
}
