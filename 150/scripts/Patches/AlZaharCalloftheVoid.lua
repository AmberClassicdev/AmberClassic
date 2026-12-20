-- NOT RETAIL. AlZaharCalloftheVoid, Call of the Void (1.0.0.132 script) with the 1.0.0.150 delay of the portals' projectiles.
-- The 132 script keeps each portal 0.4 s and fires its projectile when the portal's buff ends. The 150 data of the projectile
-- (AlZaharCalloftheVoidMissile) gained OverrideCastTime, which the 132 data lacks, and Riot's 1.0.0.151 server announces the two projectiles
-- as casts of the portals when they appear (0xB2 of each portal 0.26 s after Malzahar's cast, 40 of 40 casts read), the first impact
-- (voidslash_tar) 0.65 to 0.89 s after that (ours came 0.60 after). Here the portals last that cast time, read from the player's data, and fire as in 132.
-- Not reproduced: the projectiles announced as the portals' own casts (ours are Malzahar's, sent when they leave).
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { TargetVar = "Other1" },
    Before = {
      { Function = BBGetSpellEffect, Params = { DestVar = "PortalTime", DataField = "OverrideCastTime", SpellName = "AlZaharCalloftheVoidMissile" } },
    },
    Set = { Duration = 0, DurationVar = "PortalTime" } },
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { TargetVar = "Other2" },
    Set = { Duration = 0, DurationVar = "PortalTime" } },
}
