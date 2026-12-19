-- NOT RETAIL. VeigarEventHorizonMarker (1.0.0.132 script: the mark Event Horizon puts on enemies near its ring) with the 1.0.0.136 fix "Fixed a
-- bug where Event Horizon stopped stunning units if Veigar died" (patch notes V1.0.0.136, League of Legends wiki). The 132 mark stuns only while
-- its attacker, Veigar, is alive (BBIf Attacker CO_IS_NOT_DEAD); the test now reads the marked unit itself, which is alive whenever its buff
-- updates, so the ring stuns whether Veigar lives or not.
Patches = {
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBIf", Where = { Src1Var = "Attacker", CompareOp = "CO_IS_NOT_DEAD" }, Set = { Src1Var = "Owner" } },
}
