-- NOT RETAIL. Crystallize (1.0.0.132 script): the buff stays on the server (ServerOnlyBuff150, BbBuffRuntime.SpellBuffAdd).
-- Riot's server never sent the buff the Crystallize wall pieces carry: no BuffAdd2 of that name in the 1.0.0.150/151 replays
-- (150/replays: 27 casts of Crystallize). Its 1.0.0.150 stub has no AutoBuffActivateEffect, so the client drew nothing from it.
Patches = {
  { Global = "ServerOnlyBuff150", Value = true, New = true },
}
