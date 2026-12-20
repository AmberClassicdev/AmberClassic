-- YorickRARevive (1.0.0.132 script: Omen of Death's revenant). Riot's 150 server never sends YorickRAPetBuff2 (replay 14aa, 9 revives; 151
-- replays, 17): the buff is added as Internal, which the server does not send. Its 10 s and its code are kept.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "YorickRAPetBuff2" },
    Set = { BuffType = BUFF_Internal } },
}
