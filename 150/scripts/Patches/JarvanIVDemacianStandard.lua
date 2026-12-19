-- NOT RETAIL. JarvanIVDemacianStandard, Jarvan IV's Demacian Standard (1.0.0.132 script), with the 1.0.0.146 change (Jarvan IV's patch history on
-- the League of Legends wiki): "When targeting a location outside of Demacian Standard's range, Demacian Standard will now be cast at its maximum
-- range" toward that location. The 150 record's CastRange is 25000 (830 in 132), so the client sends the clicked point however far it is and the
-- 132 script would plant the flag there. The flag's point is brought back to the maximum range along Jarvan's facing toward it.
-- The maximum range is 800: the 150 record's key fd2d4142 (name unknown), which holds the real range of the other 25000-range spells of the
-- 150 data (DianaArc 830, HecarimUlt 1000, as the wiki gives them). The wiki of October 2012 still shows 830 for this spell: uncertain.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBGetCastSpellTargetPos", Where = { DestVar = "TargetPos" },
    Blocks = {
      { Function = "Matched" },
      { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos" } },
      { Function = BBDistanceBetweenObjectAndPoint, Params = { DestVar = "Distance", ObjectVar = "Owner", PointVar = "TargetPos" } },
      { Function = BBIf, Params = { Src1Var = "Distance", Value2 = 800, CompareOp = CO_GREATER_THAN }, SubBlocks = {
        { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 800, OffsetAngle = 0, PositionVar = "TargetPos" } },
      } },
    } },
}
