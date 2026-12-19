-- NOT RETAIL. Corrosion, Vilemaw's stacking debuff (1.0.0.150, the new Twisted Treeline; tooltip game_buff_tooltip_TTSpiderbossAttackDebuff:
-- "This unit has its armor and magic resistance reduced with each strike from Vilemaw"). "A stacking debuff that reduces your armor and
-- magic resistance by 0.5 (estimate). The debuff caps at 60 stacks. Being hit by its melee basic attacks will apply one stack, while his
-- long ranged attacks apply 4 stacks and his short ranged AoE slam attacks will apply 15 stacks" (LoL wiki, page Vilemaw, revision of
-- 29 October 2012, still so on 8 November 2012). The stacks are added by Vilemaw's spells: Vile Sting (TT_SpiderbossAttack2, 3) one, Webbing
-- (TT_SpiderbossAttack) four, the Smash's slam (TT_SpiderbossSmashCaster) fifteen.
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBGetBuffCountFromAll, Params = { DestVar = "Count", TargetVar = "Owner", BuffName = "TT_SpiderbossAttackDebuff" } },
  { Function = BBMath, Params = { Src1Var = "Count", Src1Value = 0, Src2Value = -0.5, DestVar = "Reduction", MathOp = MO_MULTIPLY } },
  { Function = BBIncStat, Params = { Stat = IncFlatArmorMod, TargetVar = "Owner", DeltaVar = "Reduction", Delta = 0 } },
  { Function = BBIncStat, Params = { Stat = IncFlatSpellBlockMod, TargetVar = "Owner", DeltaVar = "Reduction", Delta = 0 } },
}
