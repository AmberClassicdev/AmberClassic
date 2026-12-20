-- NOT RETAIL. Infuse (1.0.0.132 script: Soraka's E) with the 1.0.0.134 change "No longer affects Soraka when cast on allies and cannot be cast on
-- self" (Soraka's patch history on the League of Legends wiki; the 1.0.0.150 tooltip: "Restores @Effect5Amount@ Mana to an ally Champion (cannot
-- be cast on self)"). The 132 script gives Soraka the same mana as the ally; this patch takes that gift away (the block becomes a variable
-- nothing reads). The 150 spell data carries NotAffectSelf, so the cast on herself is refused before the script runs.
-- The 132 script also draws soraka_infuse_ally_tar on Soraka herself when the target is an ally: the mark of the mana she got. Reconstruction:
-- the 150 script is not shipped; with the gift gone, the burst on Soraka goes too (the one on the ally stays). That block becomes a variable too.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBIncPAR", Where = { TargetVar = "Owner", PARType = "PAR_MANA" },
    Block = { Function = BBSetVarInTable, Params = { DestVar = "SorakaManaNotRestored", SrcValue = 0 } } },
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellEffectCreate", Where = { BindObjectVar = "Owner", EffectName = "soraka_infuse_ally_tar.troy" },
    Block = { Function = BBSetVarInTable, Params = { DestVar = "SorakaManaFxNotDrawn", SrcValue = 0 } } },
}
