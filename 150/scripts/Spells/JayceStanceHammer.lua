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
-- The stance draws jayce_stance_melee.troy on the weapon (BUFFBONE_CSTM_WEAPON_1) for as long as it lasts: the 150 file of this buff preloads
-- it and nothing says where or when; the bone and the lifetime are this file's choice.
OnBuffActivateBuildingBlocks = {
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "jayce_stance_melee.troy", Flags = 0, EffectIDVar = "Glow", EffectIDVarTable = "InstanceVars",
    BoneName = "BUFFBONE_CSTM_WEAPON_1", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
    FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Glow", EffectIDVarTable = "InstanceVars"}},
}
