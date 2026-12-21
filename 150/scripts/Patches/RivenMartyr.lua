-- NOT RETAIL. RivenMartyr, Ki Burst (W) (1.0.0.132 script): every effect goes to one variable (Temp), which the end of the buff removes.
-- Riot's 1.0.0.150/151 servers removed only the last one of each branch: exile_W_cast_ult_02 with Blade of the Exile (42 of 42),
-- exile_W_weapon_cas without it (180 of 223, the rest are casts under the ultimate); exile_W_cast_01 (0 of 182), exile_W_cast_02 (0 of 224) and
-- exile_W_cast_ult_01 (0 of 42) play to their end. The engine kills every effect the variable held, so those that stay go to
-- variables of their own (one each: a second effect in the same variable would mark the first for removal).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "exile_W_cast_01.troy" },
    Set = { EffectIDVar = "Shown1" } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "exile_W_cast_ult_01.troy" },
    Set = { EffectIDVar = "Shown1" } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "exile_W_cast_02.troy" }, Count = 2,
    Set = { EffectIDVar = "Shown2" } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "exile_W_weapon_cas.troy" }, Count = 2,
    Blocks = {
      { Function = BBIfHasBuff, Params = { OwnerVar = "Attacker", AttackerVar = "Attacker", BuffName = "RivenFengShuiEngine" }, SubBlocks = {
        { Function = "Matched", Set = { EffectIDVar = "Shown3" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = "Matched" } } },
    } },
}
