-- NOT RETAIL. RaiseMorale (1.0.0.132 script). Special Forces Gangplank (skin 5) runs with Run2 from the cast until the passive aura is back on him 7 s
-- later (Riot's 1.0.0.150 to 152 replays: in the cast's frame, the aura's return gives Run back). His other skins have no Run2 in the 150 files; Riot's
-- server sent nothing for skins 0 and 2, and the clip for skin 1, which its list lacks.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Append = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "SkinID" } },
      { Function = BBIf, Params = { Src1Var = "SkinID", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "Run2", OwnerVar = "Owner" } },
      } },
    } },
  { Global = "OnBuffActivateBuildingBlocks", Append = {
      { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Run", OwnerVar = "Owner" } },
    } },
}
