-- NOT RETAIL. PoppyParagonManager (1.0.0.132 script). Scarlet Hammer Poppy (skin 6, poppy_redknight.skn, a skin of 1.0.0.133-150): the 1.0.0.150
-- stub preloads poppydef_buf_crimson beside poppydef_buf. No replay has a skin 6 Poppy; the swap follows the stub (a choice), as Riot's server
-- swapped the effects of the other new skins (Blackthorn Morgana, Glacial Malphite: 1.0.0.151/152 replays). poppydam_buf has no variant.
-- Its adds of PoppyParagonStats were BUFF_Internal (never sent to the 150 client); Riot sent them as BUFF_CombatEnchancer (type 2, shown,
-- 5 s: 191 adds in the 1.0.0.152 replays of Poppy). The 1.0.0.150 stub of PoppyParagonStats names the buff PoppyParagonManager with the
-- passive's icon (PoppyDefenseOfDemacia.dds), as the 1.0.0.135 notes say: "Paragon of Demacia now shows you over its icon how many stacks you have."
Patches = {
  { Global = "BuffOnBeingHitBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "poppydef_buf.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "PoppySkin150" } },
      { Function = BBIf, Params = { Src1Var = "PoppySkin150", Value2 = 6, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "PoppyDef_buf_Crimson.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
  { Global = "BuffOnHitUnitBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "poppydef_buf.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "PoppySkin150" } },
      { Function = BBIf, Params = { Src1Var = "PoppySkin150", Value2 = 6, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "PoppyDef_buf_Crimson.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
  { Global = "BuffOnBeingHitBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "PoppyParagonStats", BuffType = "BUFF_Internal" },
    Set = { BuffType = BUFF_CombatEnchancer } },
  { Global = "BuffOnHitUnitBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "PoppyParagonStats", BuffType = "BUFF_Internal" },
    Set = { BuffType = BUFF_CombatEnchancer } },
}
