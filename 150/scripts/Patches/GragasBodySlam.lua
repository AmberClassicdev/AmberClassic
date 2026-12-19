-- NOT RETAIL. GragasBodySlam, Body Slam (E) (1.0.0.132 script) with the 1.0.0.150 dash speed. The 132 script writes its own speeds (650/750/800/950/1050);
-- 1.0.0.142 made it 1050 at every rank and 1.0.0.146 lowered it (patch notes, riftpatchnotes.com). This patch reads Effect3 of the player's 150
-- spell data (the dash speed the 132 data also kept there) at Gragas's rank instead.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "DashSpeed", DestVarTable = "NextBuffVars" },
    Block = { Function = BBGetSpellEffect, Params = { DestVar = "DashSpeed", DestVarTable = "NextBuffVars", Effect = 3 } } },
}
