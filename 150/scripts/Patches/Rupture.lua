-- NOT RETAIL. Rupture (1.0.0.132 script), its ground effects as Riot's server sent them on the 1.0.0.150 protocol.
-- Warning: the 132 script draws rupture_cas_01.troy for everyone; the 150 stub preloads rupture_cas_01_green_team.troy and
-- rupture_cas_01_red_team.troy instead, and Riot's server sent the green one to Cho'Gath's team and the red one to the other
-- (LoLReplay replays of 1.0.0.151, same protocol, no Cho'Gath change in the 151 notes: 62 green and 158 red, each matching the
-- recording side in all six base-skin games; rupture_cas_01.troy itself never).
-- Battlecast Prime Cho'Gath (skin 5; particles in the 150 client, preloaded by the 150 stubs of Rupture and RupturePopup): Riot sent
-- Chogath_Battlecast_rupture_cas_red.troy as the warning (27 of 27, both games seen by the other team; the _green twin is the own
-- team's by the same rule, not seen) and Chogath_Battlecast_rupture_cas_02.troy for the spikes (26).
-- The skin is read from the caster: the 132 script reads it from the buff's owner, which is the marker cube.
-- Timing (1.0.0.144 notes: "Rupture delay normalized to 0.625 seconds"): Riot's server sent the marker's buff with a duration of 1.0 s (359 of
-- 359 in the 1.0.0.151 replays) and the knock-up and damage came 0.65 to 0.68 s after it (298 of 359 casts that hit; the marker was then
-- removed, before its second). The 132 script hits when the buff runs out (0.75 s). Here the buff lasts the 1.0 s Riot sent (BbScriptOverrides)
-- and a timer of 0.625 s ends it, which runs the shipped OnBuffDeactivate. Reconstruction: the 150 script is not shipped. TickRate 0.03 makes
-- the timer run every step.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffType = "BUFF_Damage" }, Set = { TickRate = 0.03 } },
  { Global = "BuffOnUpdateActionsBuildingBlocks", Append = {
    { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 0.625, TrackTimeVar = "RuptureTimer", TrackTimeVarTable = "InstanceVars", ExecuteImmediately = false }, SubBlocks = {
      { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
    } },
  } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "rupture_cas_01.troy" }, Count = 2, Blocks = {
    { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "ChogathSkin" } },
    { Function = BBIf, Params = { Src1Var = "ChogathSkin", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = "Matched", Set = { EffectName = "Chogath_Battlecast_rupture_cas_green.troy", EffectNameForOtherTeam = "Chogath_Battlecast_rupture_cas_red.troy" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = "Matched", Set = { EffectName = "rupture_cas_01_green_team.troy", EffectNameForOtherTeam = "rupture_cas_01_red_team.troy" } },
    } },
  } },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBGetSkinID", Where = { UnitVar = "Owner" }, Set = { UnitVar = "Attacker" } },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "rupture_cas_02.troy" }, Count = 2, Blocks = {
    { Function = BBIf, Params = { Src1Var = "skin", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = "Matched", Set = { EffectName = "Chogath_Battlecast_rupture_cas_02.troy" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = "Matched" },
    } },
  } },
}
