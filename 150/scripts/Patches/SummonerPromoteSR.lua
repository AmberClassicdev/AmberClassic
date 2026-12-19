-- NOT RETAIL. SummonerPromoteSR (1.0.0.132 script, which still runs on 1.0.0.150) with the gameplay globals of the 1.0.0.150 release's own stub of
-- this script: CastingBreaksStealth = true. The stub ships no code, but it does set these, and the 1.0.0.132 script does not. Patch notes V1.0.0.139, Summoner Spells: "Ignite and Promote now break stealth when cast."
Patches = {
  { Global = "CastingBreaksStealth", Value = true, New = true },
}
