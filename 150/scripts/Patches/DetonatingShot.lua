-- NOT RETAIL. DetonatingShot (1.0.0.132 script: Tristana's E, Explosive Shot) with the 1.0.0.150 change "Cast range now matches her attack range
-- (including per level increases from Draw a Bead)" (Tristana's patch history on the League of Legends wiki, V1.0.0.150). The 150 data gives the
-- base 550; AdjustCastInfo sets the reach to her attack range at the cast (BBGetAttackRange150, a native added for this), as BusterShot's
-- AdjustCastInfo already sets its own reach.
Patches = {
  { Global = "AdjustCastInfoBuildingBlocks", Append = {
    { Function = BBGetAttackRange150, Params = { UnitVar = "Owner", DestVar = "NewCastRange" } },
    { Function = BBSetSpellCastRange, Params = { NewRange = 0, NewRangeVar = "NewCastRange" } },
  } },
}
