-- Ziggs, Short Fuse: the passive's permanent buff. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Riot's 151 server added it to Ziggs at the spawn, before ZiggsShortFuse, as an aura of 25000 s shown on the client (BuffAdd2 type 1,
-- not hidden; spectator replays 079770ba and 87004ffe), and never removed it. The 1.0.0.150 client ships it (ZiggsPassiveBuff.luaobj:
-- PersistsThroughDeath, icon ZiggsPassiveReady.dds), so it is 150. It carries no behaviour here: the fuse is ZiggsShortFuse.
PersistsThroughDeath = true
