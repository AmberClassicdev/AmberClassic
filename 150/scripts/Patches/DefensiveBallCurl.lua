-- NOT RETAIL. DefensiveBallCurl (W) (1.0.0.132 script). Curled up, Rammus wears the RammusDBC record, which has one attack: Riot's 150 to 152
-- servers named the base attack for 786 of 786 swings under the buff, and drew evenly between his two attacks for the others. Ours drew from
-- Rammus's own record all along.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Append = {
    { Function = BBSetAttackSlots150, Params = { TargetVar = "Owner", Slot1 = 0, CritSlot = 0 } },
  } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
    { Function = BBSetAttackSlots150, Params = { TargetVar = "Owner", Clear = true } },
  } },
}
