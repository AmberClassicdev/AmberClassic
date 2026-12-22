-- NOT RETAIL. Katarina's passive, Voracity, 1.0.0.150. The globals are the 150 file's (kept by the loader). The rule is the 150 client's own text
-- (fontconfig_en_US 0.0.0.112, game_character_passiveDescription_Katarina): "Champion kills or assists reduce Katarina's cooldowns by 15
-- seconds." No gold: neither that text nor the 1.0.0.145 remake notes (wiki Katarina/Patch_history) give any, while the older
-- fontconfig_en_Scaleform4 text and the 1.0.0.132 script did (25). The 1.0.0.145 notes said "reduce Death Lotus's cooldown by 10 seconds
-- and refresh basic abilities", 15 from 1.0.0.146; this file follows the 150 text and takes 15 s off all four spells.
-- With the 150 cooldowns (Q 10-8, W 4, E 12-6) both readings give the same result: the basic spells come back at once. The blocks follow the
-- 1.0.0.132 Voracity script (katarina_spell_refresh_indicator).
KatarinaVoracity = {
  {Function = BBIf, Params = {Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO}, SubBlocks = {
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "katarina_spell_refresh_indicator.troy", Flags = 0,
      EffectIDVar = "Placeholder", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
      UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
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
-- Her fast run: Run is replaced by Run2 from 395 movement speed and given back below, once at each change. Riot's servers (1.0.0.150 to 152 replays,
-- five skins): 393.75 for 537 s without it, 395 for 16 242 s with it. The 150 character script preloads no other buff that could hold it.
OnBuffActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 1 } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetStat, Params = { Stat = GetMovementSpeed, TargetVar = "Owner", DestVar = "MS" } },
  { Function = BBIf, Params = { Src1Var = "MS", Value2 = 395, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "RunAnim", Src1VarTable = "InstanceVars", Value2 = 2, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 2 } },
      { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "Run2", OwnerVar = "Owner" } },
    } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "RunAnim", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "InstanceVars", SrcValue = 1 } },
      { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Run", OwnerVar = "Owner" } },
    } },
  } },
}
BuffOnKillBuildingBlocks = KatarinaVoracity
BuffOnAssistBuildingBlocks = KatarinaVoracity
PreLoadBuildingBlocks = {{Function = BBPreloadParticle, Params = {Name = "katarina_spell_refresh_indicator.troy"}}}
