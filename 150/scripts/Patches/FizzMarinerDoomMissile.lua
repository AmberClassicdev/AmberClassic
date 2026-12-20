-- NOT RETAIL. FizzMarinerDoomMissile (1.0.0.132 script): the shark's ground splash is named "Fizz_SharkSplash_Ground.troy " with a trailing space.
-- The 1.0.0.132 client hashed the name cut at the dot and drew it; the 1.0.0.150 client hashes the whole name, ".troy " included
-- (Patch150Wire.FxCreateGroup), so Riot's 150 server sent a hash the client cannot resolve (0x00120FE0, 11 times in the 1.0.0.151
-- replays of 150/replays, never the trimmed name) and nothing was drawn. Owner decision (20 December 2026): an effect Riot lost to a
-- naming mistake stays visible, so the name is trimmed (DATA/Particles/Fizz_SharkSplash_Ground.troybin ships in the 150 client).
-- The fish on the ground: the 1.0.0.132 script draws the orbit on the head bone; Riot's 150 server sent it with no bone (1.0.0.151 replay
-- 5944afbf, the one fish that missed; the ring keeps its head bone there, as here). Fisherman Fizz (skin 3) gets the lobster orbit that the
-- 150 stub preloads (Fizz_UltimateMissile_Orbit_Lobster.troybin; no replay shows that skin: a reconstruction, as in FizzMarinerDoomBomb).
Patches = {
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "Fizz_SharkSplash_Ground.troy " },
    Set = { EffectName = "Fizz_SharkSplash_Ground.troy" } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "Fizz_UltimateMissile_Orbit.troy" }, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "FizzSkin150" } },
      { Function = BBIf, Params = { Src1Var = "FizzSkin150", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { BoneName = "", EffectName = "Fizz_UltimateMissile_Orbit_Lobster.troy",
            EffectNameForOtherTeam = "Fizz_UltimateMissile_Orbit_Lobster.troy" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = "Matched", Set = { BoneName = "" } },
      } },
    } },
}
