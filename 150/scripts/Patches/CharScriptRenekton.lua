-- NOT RETAIL. Renekton's 1.0.0.132 character script with the looping animation Riot's 1.0.0.150/151 server plays on him when the game
-- starts and each time he comes back to life (replays, every skin): "shoulderpads", the shoulder pads. Without it that part of the model stays still.
Patches = {
  { Global = "CharOnActivateBuildingBlocks", Append = {
    { Function = BBPlayAnimation, Params = { AnimationName = "shoulderpads", ScaleTime = 0, TargetVar = "Owner", Loop = true, Blend = false, Lock = false } },
  } },
  { Global = "CharOnResurrectBuildingBlocks", Append = {
    { Function = BBPlayAnimation, Params = { AnimationName = "shoulderpads", ScaleTime = 0, TargetVar = "Owner", Loop = true, Blend = false, Lock = false } },
  } },
}
