-- NOT RETAIL. WildCards (1.0.0.132 script) as Riot's 1.0.0.150 server runs it: Twisted Fate throws the three SealFateMissile himself.
-- The 132 script spawns a hidden TestCubeRender 30 in front of him, gives it SealFateMissile and casts the three cards from it. In the
-- 1.0.0.150 replays (14aa14e8, 5f6e5c45, 97b41d48: 176 Wild Cards) no SpawnMinion goes out and the three MissileReplication name Twisted
-- Fate as caster, 0.23 s after the cast; the 150 TwistedFate.inibin lists SealFateMissile as his own seventh extra spell (slot 6), which
-- the 132 record did not. The cube, its spell, its timer and its buff go; the casts keep their aim (0 and +-28 degrees, 1000 ahead).
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpawnMinion", Where = { Skin = "TestCubeRender" }, Blocks = {} },
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSetSpell", Where = { TargetVar = "Other1" }, Blocks = {} },
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { TargetVar = "Other1" }, Count = 2, Blocks = {} },
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellCast", Where = { CasterVar = "Other1" }, Count = 3, Set = { CasterVar = "Owner", SlotNumber = 6 } },
}
