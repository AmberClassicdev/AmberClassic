-- NOT RETAIL. Will of the Ancients (1.0.0.132 script: the aura gives 30 ability power and 25% spell vamp) at its 1.0.0.150 figure. Patch
-- notes V1.0.0.133, Items: "Will of the Ancients spell vamp reduced to 20% from 25%." The 1.0.0.150 client text says the same
-- (game_item_tooltip_3152: "Grants nearby allied champions 30 Ability Power and 20% Spell Vamp").
Patches = {
  { Global = "UpdateSelfBuffActionsBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "SpellVamp_Buff" }, Set = { SrcValue = 0.2 } },
}
