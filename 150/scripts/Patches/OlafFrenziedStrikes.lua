-- NOT RETAIL. Vicious Strikes (1.0.0.132 script). It draws the glow of each axe into one variable and never removes them; Riot's 1.0.0.150/151 server
-- took both off with the buff (422 of 430, 6.1 s, the 6 s buff's end on his pass).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { BoneName = "BUFFBONE_CSTM_WEAPON_3" }, Set = { EffectIDVar = "Glow1" } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { BoneName = "BUFFBONE_CSTM_WEAPON_7" }, Set = { EffectIDVar = "Glow2" } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Glow1", EffectIDVarTable = "InstanceVars" } },
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Glow2", EffectIDVarTable = "InstanceVars" } },
  } },
}
