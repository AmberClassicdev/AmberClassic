-- NOT RETAIL. SummonerClairvoyance (1.0.0.132 script, which still runs on 1.0.0.150) with the gameplay globals of the 1.0.0.150 release's own stub of
-- this script: PersistsThroughDeath = true. The stub ships no code, but it does set these, and the 1.0.0.132 script does not. Patch notes V1.0.0.136, Summoner Spells: "Fixed a bug where Clairvoyance would disappear if the caster died."
Patches = {
  { Global = "PersistsThroughDeath", Value = true, New = true },
}
