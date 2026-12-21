-- NOT RETAIL. RemoveScurvy, Remove Scurvy (W) (1.0.0.132 script) with the 1.0.0.145 change "Now removes blinds" (patch notes 1.0.0.145,
-- riftpatchnotes.com). The 132 script removes the other crowd control types one block each; the patch adds BUFF_Blind after the last one.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellBuffRemoveType", Where = { Type = "BUFF_Suppression" },
    Blocks = {
      { Function = "Matched" },
      { Function = BBSpellBuffRemoveType, Params = { TargetVar = "Owner", Type = BUFF_Blind } },
    } },
  -- The ready icon is the buff RemoveScurvy in 1.0.0.150 (Patches/CharScriptGangplank.lua).
  { Global = "SelfExecuteBuildingBlocks", Function = "BBIfHasBuff", Where = { BuffName = "PirateScurvy" }, Set = { BuffName = "RemoveScurvy" } },
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellBuffRemove", Where = { BuffName = "PirateScurvy" }, Set = { BuffName = "RemoveScurvy" } },
}
