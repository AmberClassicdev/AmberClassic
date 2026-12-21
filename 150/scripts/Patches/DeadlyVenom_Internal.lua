-- NOT RETAIL. DeadlyVenom_Internal (1.0.0.132 script, Twitch's poison). The sixth stack's counter stands at the victim's head as the five others do:
-- the 132 script names root for that one, Riot's 150 server head (1.0.0.150/151 replays: 50 of 50).
Patches = {
  { Global = "BuffOnBeingHitBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "twitch_poison_counter_06.troy" },
    Set = { BoneName = "head" } },
}
