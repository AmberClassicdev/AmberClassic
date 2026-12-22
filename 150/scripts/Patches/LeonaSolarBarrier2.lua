-- NOT RETAIL. Eclipse after its nova struck someone (LeonaSolarBarrier2, 1.0.0.132 script): as Patches/LeonaSolarBarrier.lua,
-- her attacks keep their own clips.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBOverrideAnimation", Where = { ToOverrideAnim = "Attack1" }, Blocks = {} },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBOverrideAnimation", Where = { ToOverrideAnim = "Attack2" }, Blocks = {} },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBOverrideAnimation", Where = { ToOverrideAnim = "Attack3" }, Blocks = {} },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBOverrideAnimation", Where = { ToOverrideAnim = "Crit" }, Blocks = {} },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBClearOverrideAnimation", Where = { ToOverrideAnim = "Attack1" }, Blocks = {} },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBClearOverrideAnimation", Where = { ToOverrideAnim = "Attack2" }, Blocks = {} },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBClearOverrideAnimation", Where = { ToOverrideAnim = "Attack3" }, Blocks = {} },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBClearOverrideAnimation", Where = { ToOverrideAnim = "Crit" }, Blocks = {} },
}
