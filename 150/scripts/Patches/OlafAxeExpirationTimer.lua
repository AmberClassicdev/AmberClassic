-- NOT RETAIL. OlafAxeExpirationTimer (1.0.0.132 script: the axe on the ground; Olaf picking it up takes 6 s off Undertow's cooldown) with the
-- 1.0.0.135 change "Cooldown reduction from picking up the axe reduced to 4.5 seconds from 6" (Olaf's patch history on the League of Legends
-- wiki). The 150 tooltip says the same: "If Olaf picks up the axe, the ability's cooldown is reduced by 4.5 seconds."
-- Pentakill Olaf (skin 4, Olaf_pentakill.skn, a skin of 1.0.0.133-150): the 1.0.0.150 stub preloads olaf_pentakill_axe_totem_team_id_green/red
-- beside the base ones. No replay has a skin 4 Olaf; the swap follows the stub (a choice), as Riot's server swapped the effects of the other
-- new skins (Blackthorn Morgana, Glacial Malphite: 1.0.0.151/152 replays). The stub's olaf_pentakill_axe_trigger_02 has no particle file in
-- the 150 client and is left out.
Patches = {
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBMath", Where = { Src1Var = "Cooldown", DestVar = "Cooldown", MathOp = "MO_SUBTRACT", Src2Value = 6 }, Set = { Src2Value = 4.5 } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "olaf_axe_totem_team_id_green.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "OlafSkin150" } },
      { Function = BBIf, Params = { Src1Var = "OlafSkin150", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "olaf_pentakill_axe_totem_team_id_green.troy", EffectNameForOtherTeam = "olaf_pentakill_axe_totem_team_id_red.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
}
