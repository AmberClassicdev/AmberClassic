-- Ziggs, Short Fuse: the passive's permanent buff. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Riot's 151 server added it to Ziggs at the spawn, before ZiggsShortFuse, as an aura of 25000 s shown on the client (BuffAdd2 type 1,
-- not hidden; spectator replays 079770ba and 87004ffe), and never removed it. The 1.0.0.150 client ships it (ZiggsPassiveBuff.luaobj:
-- PersistsThroughDeath, icon ZiggsPassiveReady.dds), so it is 150. It carries no behaviour here: the fuse is ZiggsShortFuse.
PersistsThroughDeath = true
-- Short Fuse's tooltip (the 150 client fills it from the script; Riot's 1.0.0.150/151 replays, Ziggs's buff slot 0): @f1@ = the bonus
-- magic damage by level (20 at level 1, +7 per level, as ZiggsPassiveAttack deals it), @f2@ = 0.35 ability power. Without these the client shows 0.
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "HeroLevel" } },
  { Function = BBMath, Params = { Src1Var = "HeroLevel", Src1Value = 0, Src2Value = 7, DestVar = "PassiveBonus", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "PassiveBonus", Src1Value = 0, Src2Value = 13, DestVar = "PassiveBonus", MathOp = MO_ADD } },
  { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "PassiveBonus", Index = 1 } },
  { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Owner", DestVar = "AbilityPower" } },
  { Function = BBMath, Params = { Src1Var = "AbilityPower", Src1Value = 0, Src2Value = 0.35, MathOp = MO_MULTIPLY, DestVar = "PassiveAp" } },
  { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "PassiveAp", Index = 2 } },
}
