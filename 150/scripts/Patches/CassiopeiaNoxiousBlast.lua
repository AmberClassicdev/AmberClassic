-- NOT RETAIL. CassiopeiaNoxiousBlast (1.0.0.132 script): the buff stays on the server (ServerOnlyBuff150, BbBuffRuntime.SpellBuffAdd).
-- Riot's server never sent the buff the Noxious Blast placeholder carries: no BuffAdd2 of that name in the 1.0.0.150/151 replays
-- (150/replays: 128 casts of Noxious Blast), where each cast still sent its CassNoxiousSnakePlane and CassNoxious_tar effects.
Patches = {
  { Global = "ServerOnlyBuff150", Value = true, New = true },
}
