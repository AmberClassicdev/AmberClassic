-- NOT RETAIL. BusterShot (1.0.0.132 script: Tristana's R) with the 1.0.0.138 change "Tristana will now attempt to immediately attack champions
-- targeted by Explosive Shot or Buster Shot" (Tristana's patch history on the League of Legends wiki, V1.0.0.138). Explosive Shot's 1.0.0.132
-- script already orders the attack; Buster Shot's now does when its target is a champion.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Append = {
    { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
      { Function = BBIssueOrder, Params = { WhomToOrderVar = "Owner", TargetOfOrderVar = "Target", Order = AI_ATTACKTO } },
    } },
  } },
}
