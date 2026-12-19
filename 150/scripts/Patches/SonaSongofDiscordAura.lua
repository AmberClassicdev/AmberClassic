-- NOT RETAIL. SonaSongofDiscordAura (1.0.0.132 script: the aura Sona's SonaSongofDiscord gives allies) with the 1.0.0.134 aura values ("Song of Celerity aura 8/11/14/17/20 -> 4/8/12/16/20", patch notes 1.0.0.134,
-- riftpatchnotes.com). The 132 script writes its own table of the 132 values; this patch reads SonaSongofDiscord Effect1 from the player's 150 spell
-- data at Sona's rank in the song instead (the same numbers as the notes).
Patches = {
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "MSBoost", DestVarTable = "NextBuffVars" },
    Block = { Function = BBGetSpellEffect, Params = { DestVar = "MSBoost", DestVarTable = "NextBuffVars", Effect = 1, SpellName = "SonaSongofDiscord", LevelVar = "Level" } } },
}
