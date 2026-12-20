-- NOT RETAIL. SeismicShardBuff (1.0.0.132 script: the slow on the unit Seismic Shard hits, whose BuffOnUpdateStats also gives Malphite the speed
-- it takes). 1.0.0.138: "Fixed a bug where Seismic Shard's movement speed was lost if the target died" (Malphite's patch history on the League
-- of Legends wiki, 150/notes/wiki-2012/patches-132-152.json). The buff now outlives the death of its holder, so its stat update keeps
-- giving Malphite the speed for the rest of the four seconds (check scripting.bb-malphite-seismic-shard-keeps-the-stolen-speed-when-the-target-dies,
-- a champion target). Riot's way of doing it is not known (no buff of Malphite's own in the replays); a minion whose body leaves the world
-- takes the buff with it, which is not checked.
Patches = {
  { Global = "PersistsThroughDeath", Value = true, New = true },
}
