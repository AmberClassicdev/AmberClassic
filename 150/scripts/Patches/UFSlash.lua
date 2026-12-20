-- NOT RETAIL. UFSlash, Unstoppable Force (R) (1.0.0.132 script) with the 1.0.0.150 charge speed. The 132 script charges at its movement speed + 1000;
-- Riot's 150 server charged at about 1900 (10 charges in the 1.0.0.150 replays, WaypointGroupWithSpeed 0x61: 1804 to 1904, 1888 for 6 of them;
-- 1.0.0.151: 1860 to 1946), which is movement speed + 1500 for a Malphite running at 300 to 400. Before (20 December 2026) a charge took about
-- 1.5 times as long as Riot's. Choice without a patch note: the 1500 (the later wiki's "1500 + movement speed"), the spread fitting a speed-bound term.
-- Unstoppable Force's hit particle: Riot's 150 server bound UnstoppableForce_tar to Malphite, one per unit hit (1.0.0.150 replay 14aa14e8:
-- 3 charges, 11 tar all bound to Malphite beside 11 UnstoppableForce_stun on the units; 1.0.0.151 707c7a20 the same); the 132 script binds it
-- to the unit. Glacial Malphite (skin 5, a skin of 1.0.0.133-150): the 150 stub preloads malphite_glacial_unstopable_force_tar and Riot sent it
-- in place of UnstoppableForce_tar for that skin, bound the same way (1.0.0.152 replay 4a5e7a61: 7, no UnstoppableForce_tar).
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBMath", Where = { DestVar = "SlashSpeed", Src1Var = "MoveSpeed" }, Set = { Src2Value = 1500 } },
  { Global = "BuffOnMoveSuccessBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "UnstoppableForce_tar.troy" }, Count = 1, Blocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "MalphiteSkin150" } },
      { Function = BBIf, Params = { Src1Var = "MalphiteSkin150", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = "Matched", Set = { EffectName = "Malphite_Glacial_Unstopable_Force_Tar.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched", Set = { BindObjectVar = "Owner", TargetObjectVar = "Owner" } } } },
    } },
}
