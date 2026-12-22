-- NOT RETAIL. Eclipse (LeonaSolarBarrier): Riot's server plays Leona's Spell2_open at the cast (141/141 casts, same instant) and Spell2_close
-- when the barrier ends, just before the nova (106 opens and 106 closes in the 1.0.0.151 spectator replays). The 1.0.0.132 script plays
-- neither; Leona is unchanged in the 1.0.0.151 notes and both clips are in Leona's 1.0.0.150 .blnd, so the 151 traffic is taken. Riot's flags
-- word is 0x1 (loop) for both, 246 of 246 opens and closes.
-- Riot's server replaces her idles and her run during the barrier, never her attacks (1.0.0.145 to 152 replays, 340 casts: Idle1-4 -> Spell2_idle, Run ->
-- Spell2_run, nothing else; the fourth attack slot below has the shield swing itself): the shipped Attack1-3 and Crit replacements are taken out.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBOverrideAnimation", Where = { ToOverrideAnim = "Attack1" }, Blocks = {} },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBOverrideAnimation", Where = { ToOverrideAnim = "Attack2" }, Blocks = {} },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBOverrideAnimation", Where = { ToOverrideAnim = "Attack3" }, Blocks = {} },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBOverrideAnimation", Where = { ToOverrideAnim = "Crit" }, Blocks = {} },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBClearOverrideAnimation", Where = { ToOverrideAnim = "Attack1" }, Blocks = {} },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBClearOverrideAnimation", Where = { ToOverrideAnim = "Attack2" }, Blocks = {} },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBClearOverrideAnimation", Where = { ToOverrideAnim = "Attack3" }, Blocks = {} },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBClearOverrideAnimation", Where = { ToOverrideAnim = "Crit" }, Blocks = {} },
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "LeonaSolarBarrier" }, Before = {
      { Function = BBPlayAnimation, Params = { AnimationName = "Spell2_open", ScaleTime = 0, TargetVar = "Owner", Loop = true, Blend = true, Lock = false } },
    } },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBIf", Where = { Src1Var = "Owner", CompareOp = "CO_IS_NOT_DEAD" }, Before = {
      { Function = BBPlayAnimation, Params = { AnimationName = "Spell2_close", ScaleTime = 0, TargetVar = "Owner", Loop = true, Blend = true, Lock = false } },
    } },
  -- While the barrier is up she swings in her fourth attack slot (0x43 of 0x0C/0x1A in Riot's 1.0.0.150 and 1.0.0.151 replays: 277 of 302 attacks, against
  -- 232 of 991 without it).
  { Global = "OnBuffActivateBuildingBlocks", Append = {
      { Function = BBSetAttackSlots150, Params = { TargetVar = "Owner", Slot1 = 3, CritSlot = 4 } },
    } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
      { Function = BBSetAttackSlots150, Params = { TargetVar = "Owner", Clear = true } },
    } },
}
