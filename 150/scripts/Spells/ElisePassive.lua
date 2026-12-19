-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Spider Swarm (see CharScriptElise). At Elise's death the form ends and the readied spiderlings are lost, as in the RiotZed 4.17 kit (git.riotzed.com/RiotZed/server-public, MIT)
-- (the 150 rule is not known).
BuffOnDeathBuildingBlocks = {
  { Function = BBSpellBuffClear, Params = { TargetVar = "Owner", BuffName = "EliseSpiderlingsReady" } },
  { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "EliseR", ResetDuration = 0 } },
}
