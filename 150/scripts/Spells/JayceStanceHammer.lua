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
-- The stance draws jayce_stance_melee.troy on the right shoulder pad ("R_ShoudlerPad", the skeleton's spelling), the bone Riot's 1.0.0.151
-- server named (replays of 151 games; Jayce has no change in 151). The 150 file of this buff preloads it; the lifetime (the stance's) is this
-- file's choice.
OnBuffActivateBuildingBlocks = {
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", PosVar = "Owner", EffectName = "jayce_stance_melee.troy", Flags = 0, EffectIDVar = "Glow", EffectIDVarTable = "InstanceVars",
    BoneName = "R_ShoudlerPad", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
    FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Glow", EffectIDVarTable = "InstanceVars"}},
}
