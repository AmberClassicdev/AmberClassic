-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- A Spinning Axe in hand. Draven's next attack that hits a unit (not a structure) deals DravenSpinning's Effect2 (45/55/65/75/85)% of his
-- total attack damage more, physical, and Wicked Blades' bleed (DravenDot) even without a critical strike; one axe is spent. The axe
-- bounces off the target and lands after DravenSpinningReturn's MissileFixedTravelTime (1.2 s in the 150 data, the flight the client draws;
-- the wiki's "landing 2 seconds later" first appears on 5 December 2012 with no patch change to the axe) where Draven will be by then if he
-- keeps walking his path ("a location determined by Draven's current movement direction and speed", the same wiki text), or 75 units ahead
-- of him when he stands, and lies there 1.2 s (DravenSpinningReturnCatch). Reconstruction: the 75 ahead of a standing Draven (RiotZed 4.17)
-- and the ground time are not from a 2012 source.
-- The returning axe is DravenSpinningReturn (ExtraSpell4), a missile that homes on a unit (CastType 1): it flies from the unit struck to a
-- placemarker spawned on the landing point, the TestCubeRender and ExpirationTimer that the 150 DravenSpinningReturn file preloads.
-- The axes in hand are drawn by DravenPassive (spin clips, glow, attack missile).
-- The hit itself is CharScriptDraven's CharOnHitUnit: one attack spends one axe whatever the number in hand. A BuffOnHitUnit here that
-- removes a stack of this buff runs once per stack (BbBuffRuntime.RunsPerStack, retail's one entry per stack), so with two axes in
-- hand one attack threw both and dealt both bonuses (0.1.17: 270 % instead of 185 %). Riot's traffic (1.0.0.151 replays, Draven unchanged
-- in 151) shows one DravenSpinningReturn per attack.
-- The right-hand axe leaves (one axe in hand; with two the left goes first): Spell1_RWpn_off, looped and unblended (flags 0x81), as the
-- attack leaves. Riot's traffic (1.0.0.151 replays): 0.22 s after the cast of DravenSpinningAttack / ...Crit, never with the left-hand pair,
-- and the catch clip is the next one (411 of 593), else the next spin.
BuffOnLaunchAttackBuildingBlocks = {
  { Function = BBGetBuffCountFromCaster, Params = { DestVar = "Axes", TargetVar = "Owner", CasterVar = "Owner", BuffName = "DravenSpinningAttack" } },
  { Function = BBIf, Params = { Src1Var = "Axes", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell1_RWpn_off", ScaleTime = 0, TargetVar = "Owner", Loop = true, Blend = false, Lock = false } },
  } },
}
