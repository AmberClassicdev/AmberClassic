-- NOT RETAIL. Katarina's passive, Voracity, 1.0.0.150. The globals are the 150 file's (kept by the loader). The rule is the 150 client's own text
-- (fontconfig_en_Scaleform4, game_character_passiveDescription_Katarina): "After a champion kill or assist, Katarina gains 25 gold and her
-- cooldowns are reduced by 15 seconds." The blocks follow the 1.0.0.132 Voracity script (gold, katarina_spell_refresh_indicator), with the
-- 15 s taken off all four spells instead of resetting the three basic ones.
KatarinaVoracity = {
  {Function = BBIf, Params = {Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO}, SubBlocks = {
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "katarina_spell_refresh_indicator.troy", Flags = 0,
      EffectIDVar = "Placeholder", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
      UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    {Function = BBIncGold, Params = {TargetVar = "Owner", Delta = 25}},
    {Function = BBGetSlotSpellInfo, Params = {DestVar = "CD", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellCooldownTime}},
    {Function = BBMath, Params = {Src1Var = "CD", Src1Value = 0, Src2Value = 15, DestVar = "CD", MathOp = MO_SUBTRACT}},
    {Function = BBMath, Params = {Src1Var = "CD", Src1Value = 0, Src2Value = 0, DestVar = "CD", MathOp = MO_MAX}},
    {Function = BBSetSlotSpellCooldownTime, Params = {SrcVar = "CD", SrcValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      SpellSlotValue = 0, OwnerVar = "Owner"}},
    {Function = BBGetSlotSpellInfo, Params = {DestVar = "CD", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellCooldownTime}},
    {Function = BBMath, Params = {Src1Var = "CD", Src1Value = 0, Src2Value = 15, DestVar = "CD", MathOp = MO_SUBTRACT}},
    {Function = BBMath, Params = {Src1Var = "CD", Src1Value = 0, Src2Value = 0, DestVar = "CD", MathOp = MO_MAX}},
    {Function = BBSetSlotSpellCooldownTime, Params = {SrcVar = "CD", SrcValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      SpellSlotValue = 1, OwnerVar = "Owner"}},
    {Function = BBGetSlotSpellInfo, Params = {DestVar = "CD", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellCooldownTime}},
    {Function = BBMath, Params = {Src1Var = "CD", Src1Value = 0, Src2Value = 15, DestVar = "CD", MathOp = MO_SUBTRACT}},
    {Function = BBMath, Params = {Src1Var = "CD", Src1Value = 0, Src2Value = 0, DestVar = "CD", MathOp = MO_MAX}},
    {Function = BBSetSlotSpellCooldownTime, Params = {SrcVar = "CD", SrcValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      SpellSlotValue = 2, OwnerVar = "Owner"}},
    {Function = BBGetSlotSpellInfo, Params = {DestVar = "CD", SpellSlotValue = 3, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellCooldownTime}},
    {Function = BBMath, Params = {Src1Var = "CD", Src1Value = 0, Src2Value = 15, DestVar = "CD", MathOp = MO_SUBTRACT}},
    {Function = BBMath, Params = {Src1Var = "CD", Src1Value = 0, Src2Value = 0, DestVar = "CD", MathOp = MO_MAX}},
    {Function = BBSetSlotSpellCooldownTime, Params = {SrcVar = "CD", SrcValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      SpellSlotValue = 3, OwnerVar = "Owner"}},
  }},
}
BuffOnKillBuildingBlocks = KatarinaVoracity
BuffOnAssistBuildingBlocks = KatarinaVoracity
PreLoadBuildingBlocks = {{Function = BBPreloadParticle, Params = {Name = "katarina_spell_refresh_indicator.troy"}}}
