-- NOT RETAIL. IreliaEquilibriumStrike (1.0.0.132 script).
-- Frostblade Irelia (skin 4, irelia_frost_blade.skn, a skin of 1.0.0.133-150): the 1.0.0.150 stub preloads irelia_frostblade_equilibriumstrike_tar and _tar_02, and Riot's server
-- picks a skin's variant itself (Jax skin 7, Twisted Fate skin 7 in the 1.0.0.150 replays). No replay has a Frostblade Irelia (four games, skin 0).
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "irelia_equilibriumStrike_tar_01.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "IreliaSkin150" } },
      { Function = BBIf, Params = { Src1Var = "IreliaSkin150", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "irelia_frostblade_equilibriumstrike_tar.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "irelia_equilibriumStrike_tar_02.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "IreliaSkin150" } },
      { Function = BBIf, Params = { Src1Var = "IreliaSkin150", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "irelia_frostblade_equilibriumstrike_tar_02.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
}
