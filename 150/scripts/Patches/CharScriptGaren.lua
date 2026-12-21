-- NOT RETAIL. CharScriptGaren (1.0.0.132 character script) with Judgment's tooltip at 1.0.0.150: "(+@f1@)" is the part of each second's damage
-- that comes from his total attack damage, 70/80/90/100/110% by rank (1.0.0.145 notes, as GarenBladestorm's patch deals it; the wiki of 22/10/2012
-- "+70/80/90/100/110% AD"). Riot's 1.0.0.151 replays send 46.0 at rank 1 for a 66 attack damage Garen (0.7 x 66). The 132 script writes 0.
Patches = {
  { Global = "UpdateSelfBuffActionsBuildingBlocks", Append = {
    { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 2, DestVar = "ELevel" } },
    { Function = BBIf, Params = { Src1Var = "ELevel", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
      { Function = BBGetTotalAttackDamage, Params = { TargetVar = "Owner", DestVar = "TotalAD" } },
      { Function = BBMath, Params = { Src1Var = "ELevel", Src1Value = 0, Src2Value = 0.1, MathOp = MO_MULTIPLY, DestVar = "JudgmentRatio" } },
      { Function = BBMath, Params = { Src1Var = "JudgmentRatio", Src1Value = 0, Src2Value = 0.6, MathOp = MO_ADD, DestVar = "JudgmentRatio" } },
      { Function = BBMath, Params = { Src1Var = "TotalAD", Src2Var = "JudgmentRatio", Src1Value = 0, Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "JudgmentBonus" } },
      { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "JudgmentBonus", Index = 1, SlotNumber = 2, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
    } },
  } },
}
