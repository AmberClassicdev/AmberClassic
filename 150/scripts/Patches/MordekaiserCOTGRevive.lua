-- NOT RETAIL. MordekaiserCOTGRevive (1.0.0.132 script: the buff on Mordekaiser that raises the ghost of the champion Children of the Grave
-- killed) for the 1.0.0.141 change "Mordekaiser can now recast Children of the Grave while the ghost is active to control it" (patch notes
-- V1.0.0.141, League of Legends wiki). The ghost (Other1, BBCloneUnitPet) is kept in Mordekaiser's CharVars for MordekaiserCotGGuide, the
-- spell that orders it (150/scripts/Spells/MordekaiserCotGGuide.lua).
Patches = {
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBGetPAROrHealth", Where = { DestVar = "Temp1", OwnerVar = "Other1" },
    Before = {
      { Function = BBSetVarInTable, Params = { DestVar = "CotGGhost", DestVarTable = "CharVars", SrcVar = "Other1" } },
    } },
}
