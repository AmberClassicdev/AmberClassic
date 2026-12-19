-- NOT RETAIL. XenZhaoComboAutoFinish (1.0.0.132 script) at 1.0.0.150: Three Talon Strike's cooldown, which the script sets when the combo ends, is read from the
-- player's 150 data (XenZhaoComboTarget Cooldown of the rank: 9/8/7/6/5, Xin Zhao's wiki page of October 2012) instead of 10 at every rank.
Patches = {
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "CooldownByLevel" },
    Block = { Function = BBGetSpellEffect, Params = { DestVar = "CooldownByLevel", SpellName = "XenZhaoComboTarget", DataField = "Cooldown",
      DataFieldByLevel = true, LevelVar = "Level" } } },
}
