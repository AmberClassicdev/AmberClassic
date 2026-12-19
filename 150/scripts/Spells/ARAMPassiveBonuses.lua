-- NOT RETAIL, Reconstruction (1.0.0.150 ARAM, Proving Grounds): the 1.0.0.150 client ships Spells/ARAMPassiveBonuses.luaobj with its tooltip
-- globals only (BuffName MurderBridgeBuff, MurderBridgeAura.dds, PersistsThroughDeath). Its tooltip (fontconfig_en_US.txt,
-- game_buff_tooltip_MurderBridgeBuff: "Proving Grounds Aura: Increased Mana Regeneration, Gains Experience Passively, 20% Reduced Healing
-- Effects") names three effects:
-- - the 20% reduction of every heal the holder receives, written here as the holder's own BuffOnHeal (the shipped form of a heal factor,
--   Spells/SpiritVisage.luaobj's), 0.8 from the tooltip;
-- - the passive experience, which is the map's own ambient experience (LEVELS/Map3/Constants.var ai_AmbientXPAmount 5 every
--   ai_AmbientXPInterval 1 s), paid by the engine and not by this buff;
-- - the increased mana regeneration, left out: no source of the 1.0.0.150 period gives its amount.
BuffOnHealBuildingBlocks = {
  {
    Function = BBIf,
    Params = { Src1Var = "Health", Value2 = 0, CompareOp = CO_GREATER_THAN_OR_EQUAL },
    SubBlocks = {
      {
        Function = BBMath,
        Params = { Src1Var = "Health", Src1Value = 0, Src2Value = 0.8, DestVar = "EffectiveHeal", MathOp = MO_MULTIPLY },
      },
      { Function = BBSetReturnValue, Params = { SrcVar = "EffectiveHeal" } },
    },
  },
}
