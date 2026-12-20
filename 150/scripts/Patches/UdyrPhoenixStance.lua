-- NOT RETAIL. UdyrPhoenixStance (1.0.0.132 script): the stance's character layer replaces the layer of the stance before it. Riot's server
-- sends PopCharacterData with the previous stance's id just before every ChangeCharacterData of a stance (119 pops for 120 pushes in the one
-- replay that has Udyr, 1.0.0.152 93c230fb; no replay of 1.0.0.150 or 151 has him, and the notes of 151 and 152 list no change for him).
-- The 132 script pushes and never pops. The 150 server's own blocks are not in the client: the id kept in CharVars is a choice.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBPushCharacterData", Where = { SkinName = "UdyrPhoenix" }, Count = 1, Blocks = {
      { Function = BBPopCharacterData, Params = { TargetVar = "Owner", IDVar = "StanceLayer150", IDVarTable = "CharVars" } },
      { Function = "Matched" },
      { Function = BBSetVarInTable, Params = { DestVar = "StanceLayer150", DestVarTable = "CharVars", SrcVar = "CasterID", SrcVarTable = "InstanceVars" } },
    } },
}
