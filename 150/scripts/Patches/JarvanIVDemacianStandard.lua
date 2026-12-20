-- NOT RETAIL. JarvanIVDemacianStandard, Jarvan IV's Demacian Standard (1.0.0.132 script), with the 1.0.0.146 change (Jarvan IV's patch history on
-- the League of Legends wiki): "When targeting a location outside of Demacian Standard's range, Demacian Standard will now be cast at its maximum
-- range" toward that location. The 150 record's CastRange is 25000 (830 in 132), so the client sends the clicked point however far it is and the
-- 132 script would plant the flag there. The flag's point is brought back to the maximum range along Jarvan's facing toward it.
-- The maximum range is 830, as Riot's server planted it: in the 1.0.0.151 replays (150/replays/151, no 151 note for Jarvan IV; no 1.0.0.150
-- replay has a Demacian Standard), 96 flags (0x7A JarvanIVStandard) against the cast's clicked point: every click past 830 from the launch
-- point puts the flag at 830 (25 of 31 at 828-830, the others where Jarvan moved during the 0.115 s cast), closer clicks at the click. The
-- wiki of October 2012 gives 830 too; the 150 record's key fd2d4142 (800, read before as the range) is not it.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBGetCastSpellTargetPos", Where = { DestVar = "TargetPos" },
    Blocks = {
      { Function = "Matched" },
      { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos" } },
      { Function = BBDistanceBetweenObjectAndPoint, Params = { DestVar = "Distance", ObjectVar = "Owner", PointVar = "TargetPos" } },
      { Function = BBIf, Params = { Src1Var = "Distance", Value2 = 830, CompareOp = CO_GREATER_THAN }, SubBlocks = {
        { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 830, OffsetAngle = 0, PositionVar = "TargetPos" } },
      } },
    } },
}
