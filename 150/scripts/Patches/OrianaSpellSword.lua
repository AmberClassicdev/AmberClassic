-- NOT RETAIL. OrianaSpellSword (1.0.0.132 script, Clockwork Windup) with the tooltip number the 1.0.0.150 tooltip adds. The 150 buff tooltip
-- (game_buff_tooltip_OrianaSpellSword) reads "Orianna's basic attacks deal @f2@ plus @f1@% of her Ability Power as bonus magic damage"; the
-- 132 script fills @f2@ (base damage) and @f3@ (total) only. @f1@ is the ratio of 1.0.0.142, "Ability power ratio reduced to 0.15 from 0.2"
-- (Orianna's patch history on the League of Legends wiki), shown as a percentage. The damage numbers themselves are rows
-- (BbScriptOverrides.Line150.OtoR.Orianna.cs).
Patches = {
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBSetBuffToolTipVar", Where = { ValueVar = "BaseDamage", Index = 2 },
    Before = {
      { Function = BBSetBuffToolTipVar, Params = { Value = 15, Index = 1 } },
    } },
}
