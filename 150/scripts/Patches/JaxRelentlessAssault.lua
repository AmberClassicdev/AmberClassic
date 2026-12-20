-- NOT RETAIL. JaxRelentlessAssault (1.0.0.132 spell script, its buff, which still runs on 1.0.0.150): the third-hit buff JaxRelentlessAttack (the swap to the
-- empowered attack of Grandmaster's Might) is an Aura shown on the client in 132. Riot's 1.0.0.150/151 servers never sent it: no BuffAdd or
-- BuffRemove of JaxRelentlessAttack in the replays (150: 182 JaxRelentlessAttack casts, 151: 676), while the attack's cast and its
-- RelentlessAssault_tar.troy went out. The buff becomes Internal (kept on the server, not sent), its gate and its attack override unchanged.
Patches = {
  { Global = "BuffOnHitUnitBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "JaxRelentlessAttack" }, Set = { BuffType = BUFF_Internal } },
}
