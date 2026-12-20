-- NOT RETAIL. ExpirationTimer (1.0.0.132 script): the buff stays on the server (ServerOnlyBuff150, BbBuffRuntime.SpellBuffAdd).
-- Riot's server never sent it: no BuffAdd2 named ExpirationTimer among the 276 385 of the 1.0.0.150/151 replays (150/replays, 77 games),
-- while spells whose placeholders carry it (37 shipped scripts add it; Cassiopeia's Q and W among them) were cast there.
Patches = {
  { Global = "ServerOnlyBuff150", Value = true, New = true },
}
