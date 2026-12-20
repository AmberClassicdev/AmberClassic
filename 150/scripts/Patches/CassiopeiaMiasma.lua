-- NOT RETAIL. CassiopeiaMiasma (1.0.0.132 script): the buff stays on the server (ServerOnlyBuff150, BbBuffRuntime.SpellBuffAdd).
-- Riot's server never sent the buff the Miasma placeholder carries: no BuffAdd2 of that name in the 1.0.0.150/151 replays (150/replays:
-- 72 casts of Miasma). Its 1.0.0.150 stub names AcidTrail_buf.troy as AutoBuffActivateEffect, which the client drew from our add; the
-- replay with Cassiopeia (066b4dba) has no AcidTrail_buf at all (the other 230 of the replays are Singed's Poison Trail), so it goes too.
Patches = {
  { Global = "ServerOnlyBuff150", Value = true, New = true },
}
