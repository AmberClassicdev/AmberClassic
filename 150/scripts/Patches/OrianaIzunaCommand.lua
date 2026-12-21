-- NOT RETAIL. OrianaIzunaCommand (1.0.0.132 script, Command: Attack): the buff of the ball's flight looks at the ball at every step instead of every
-- 0.25 s, so that W and R come back 0.2 s before the landing, not up to 0.25 s later (OrianaIzuna.lua). TickRate 0.03 is under the 33 ms step.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "OrianaIzuna" }, Count = 3, Set = { TickRate = 0.03 } },
}
