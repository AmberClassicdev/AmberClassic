-- NOT RETAIL. FizzMarinerDoomMissile (1.0.0.132 script): the shark's ground splash is named "Fizz_SharkSplash_Ground.troy " with a trailing space.
-- The 1.0.0.132 client hashed the name cut at the dot and drew it; the 1.0.0.150 client hashes the whole name, ".troy " included
-- (Patch150Wire.FxCreateGroup), so Riot's 150 server sent a hash the client cannot resolve (0x00120FE0, 11 times
-- in the 1.0.0.151 replays of 150/replays, never the trimmed name) and nothing was drawn. Our wire converts the 132 stem hash and would draw it: the block goes.
Patches = {
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "Fizz_SharkSplash_Ground.troy " },
    Blocks = { } },
}
