-- NOT RETAIL. AbsoluteZero, Nunu's Absolute Zero (1.0.0.132 script) with the 1.0.0.142 change (Nunu's patch history on the League of Legends
-- wiki): "Minimum interrupted damage increased to 12.5% from 0" and "Maximum interrupted damage increased to 87.5% from 70". An interrupted
-- channel deals 0.25 x the seconds channelled of the full damage (ChannelingCancelStop: TotalTime = LifeTime x 0.25, the PercentOfAttack of the
-- blast), which reaches 0.75 at the 3 s channel's end (the wiki's "70%" for the last moment before it completes). Reconstruction: 12.5% is
-- added to that share, so the share runs from 12.5% to 87.5% (0.125 + 0.25 x 3), the two figures of the note.
Patches = {
  { Global = "ChannelingCancelStopBuildingBlocks", Function = "BBMath", Where = { DestVar = "TotalTime" },
    Blocks = {
      { Function = "Matched" },
      { Function = BBMath, Params = { Src1Var = "TotalTime", Src1Value = 0, Src2Value = 0.125, MathOp = MO_ADD, DestVar = "TotalTime" } },
    } },
}
