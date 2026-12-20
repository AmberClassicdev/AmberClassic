-- NOT RETAIL. MonkeyKingDoubleAttack (1.0.0.132 script: Wukong's Q, Crushing Blow) with the 1.0.0.147b change "Now grants an additional 125
-- Attack Range for the attack" (patch notes V1.0.0.147b, League of Legends wiki, revision of 26 September 2012): the buff that arms the attack
-- adds 125 flat attack range while it lasts.
-- Riot's BuffAdd2 of MonkeyKingDoubleAttackDebuff (the armor reduction) carries BUFF_Shred, 27, where the 1.0.0.132 script adds a
-- BUFF_CombatDehancer (150/151 replays, 45 adds).
Patches = {
  { Global = "BuffOnUpdateStatsBuildingBlocks", Append = {
    { Function = BBIncStat, Params = { Stat = IncFlatAttackRangeMod, TargetVar = "Owner", Delta = 125 } },
  } },
  { Global = "BuffOnHitUnitBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "MonkeyKingDoubleAttackDebuff" }, Set = { BuffType = BUFF_Shred } },
}
