-- NOT RETAIL. HextechGunbladeSpell (1.0.0.132 script, item 3146). Its slow is the buff BilgewaterCutlass in 132; Riot's 1.0.0.150 line added
-- HextechGunbladeDebuff (1.0.0.151 replays: 5 of 5 uses on a hero, type 10, 3 s), so the icon is the Gunblade's (Spells/HextechGunbladeDebuff.lua).
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "BilgewaterCutlass" },
    Set = { BuffName = "HextechGunbladeDebuff" } },
}
