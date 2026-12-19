-- NOT RETAIL. SonaAriaofPerseveranceAura (1.0.0.132 script: the aura Sona's SonaAriaofPerseverance gives allies) with the 1.0.0.134 aura values ("Aria of Perseverance aura 7/9/11/13/15 -> 3/6/9/12/15", patch notes 1.0.0.134,
-- riftpatchnotes.com). The 132 script writes its own table of the 132 values; this patch reads SonaAriaofPerseverance Effect1 from the player's 150 spell
-- data at Sona's rank in the song instead (the same numbers as the notes).
Patches = {
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "ARMRBoost", DestVarTable = "NextBuffVars" },
    Block = { Function = BBGetSpellEffect, Params = { DestVar = "ARMRBoost", DestVarTable = "NextBuffVars", Effect = 1, SpellName = "SonaAriaofPerseverance", LevelVar = "Level" } } },
}
