-- NOT RETAIL. BusterShot (1.0.0.132 script: Tristana's R) with the 1.0.0.138 change "Tristana will now attempt to immediately attack champions
-- targeted by Explosive Shot or Buster Shot" (Tristana's patch history on the League of Legends wiki, V1.0.0.138). Explosive Shot's 1.0.0.132
-- script already orders the attack; Buster Shot's now does when its target is a champion.
-- Knockback 400/600/800 instead of the 1.0.0.132 script's 600/800/1000: Riot's 151/152 servers (WaypointGroupWithSpeed at 1500 after each
-- BusterShot cast, 71 knocks of 16 replays) throw champions about 410 units before minute 20, about 610 from minute 14 and about 810 after
-- minute 30, three ranks 200 apart; no patch note from 1.0.0.133 to 152 touches the knockback, so the value is taken for 150. The rank-by-time
-- reading is ours (the replays don't name the rank).
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "KnockBackDistance" },
    Set = { SrcValueByLevel = { 400, 600, 800 } } },
  { Global = "TargetExecuteBuildingBlocks", Append = {
    { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
      { Function = BBIssueOrder, Params = { WhomToOrderVar = "Owner", TargetOfOrderVar = "Target", Order = AI_ATTACKTO } },
    } },
  } },
}
