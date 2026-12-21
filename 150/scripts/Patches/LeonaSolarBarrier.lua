-- NOT RETAIL. Eclipse (LeonaSolarBarrier): Riot's server plays Leona's Spell2_open at the cast (141/141 casts, same instant) and Spell2_close
-- when the barrier ends, just before the nova (106 opens and 106 closes in the 1.0.0.151 spectator replays). The 1.0.0.132 script plays
-- neither; Leona is unchanged in the 1.0.0.151 notes and both clips are in Leona's 1.0.0.150 .blnd, so the 151 traffic is taken. Riot's flags
-- word is 0x1 for both; its bits are not mapped to the script's Loop/Lock/Blend (choice: a one-shot unlocked play, Lock = false so the
-- deactivation does not hold Leona's attacks).
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "LeonaSolarBarrier" }, Before = {
      { Function = BBPlayAnimation, Params = { AnimationName = "Spell2_open", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = true, Lock = false } },
    } },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBIf", Where = { Src1Var = "Owner", CompareOp = "CO_IS_NOT_DEAD" }, Before = {
      { Function = BBPlayAnimation, Params = { AnimationName = "Spell2_close", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = true, Lock = false } },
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
