-- NOT RETAIL. CamouflageStealth (1.0.0.132 script, Teemo's passive). The attack speed Teemo gets as he leaves stealth is the buff CamouflageBuff in
-- 132; Riot's 1.0.0.150 server added TeemoCamouflageStealthTT instead (150: 14 of 14, 151: 311, type 2, 3 s), whose stub has the same icon and name
-- (Spells/TeemoCamouflageStealthTT.lua).
Patches = {
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "CamouflageBuff" },
    Set = { BuffName = "TeemoCamouflageStealthTT" } },
}
