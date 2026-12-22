-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script empty; CharScriptHecarim preloads it).
-- Spirit of Dread's whole-body clip while Hecarim stands still: HecarimW.lua replaces Idle1 to Idle4 by Spell2_Fullbody and adds this hidden buff
-- for 1 s, whose end gives them back (Riot's 1.0.0.150 to 152 replays: 1.0 to 1.25 s after the cast).
OnBuffDeactivateBuildingBlocks = {
  { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Idle1", OwnerVar = "Owner" } },
  { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Idle2", OwnerVar = "Owner" } },
  { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Idle3", OwnerVar = "Owner" } },
  { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Idle4", OwnerVar = "Owner" } },
}
