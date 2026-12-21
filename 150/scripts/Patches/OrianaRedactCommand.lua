-- NOT RETAIL. OrianaRedactCommand (1.0.0.132 script, Command: Protect): the buff of the ball's flight looks at the ball at every step, for the same
-- reason as OrianaIzunaCommand.lua (OrianaRedact.lua).
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "OrianaRedact" }, Count = 3, Set = { TickRate = 0.03 } },
}
