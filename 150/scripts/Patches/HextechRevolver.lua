-- NOT RETAIL. HextechRevolver (1.0.0.132 buff script of Hextech Revolver, 3145, which still runs on 1.0.0.150): 15% spell vamp. Patch notes
-- V1.0.0.134, Items: "Hextech Revolver: spell vamp reduced to 12% from 15%." The 1.0.0.150 client text says the same
-- (game_item_description_3145: "UNIQUE Passive: +12% Spell Vamp").
Patches = {
  { Global = "BuffOnUpdateStatsBuildingBlocks", Function = "BBIncStat", Where = { Stat = "IncPercentSpellVampMod" }, Set = { Delta = 0.12 } },
}
