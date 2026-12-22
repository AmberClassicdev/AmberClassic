-- NOT RETAIL. EzrealArcaneShift (1.0.0.132 script): the bolt leaves the ground where Ezreal lands. All 463 EzrealArcaneShiftMissile packets of
-- Riot's replays (1.0.0.150 and 151 among them) have the launch position bit (0x08 of the cast info) and his own ground position; the
-- 132 script leaves the start to the client, which takes his head bone. The same point for the server, so only the drawing changes.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellCast", Where = { OverrideCastPosition = false }, Count = 3,
    Set = { OverrideCastPosition = true, OverrideCastPosVar = "Owner" } },
}
