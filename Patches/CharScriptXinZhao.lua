-- CharScriptXinZhao (1.0.0.132 character script): the Challenge buff XenZhaoPuncture is added again on resurrection as BUFF_Internal, while
-- the first add (CharOnActivate) is BUFF_Aura. Riot's server sent XenZhaoPuncture typed Aura (1) every time
-- (1.0.0.151 replays: 9 adds, type 1, 25000 s and 24935 s). The buff persists through death and the re-add replaces it, so as Internal
-- (never sent on 150) the Challenge icon would leave the client after Xin Zhao's first death. Choice: no replay shows a resurrection re-add.
--
-- Battle Cry's passive buff XenZhaoBattleCryPassive (1.0.0.132: added again at every rank of Battle Cry, slot 1). Riot's server in 1.0.0.151
-- replays (9 games, 141 rank-ups of Xin Zhao; 1.0.0.151 changed nothing of this): the buff is added when Battle Cry gets its first rank, replaced
-- (0x2F, its weapon effect removed and created again) at each rank of another spell while Battle Cry is at rank 1 (51 of 51 seen by a spectator),
-- and never touched at Battle Cry's ranks 2 to 5 (0 of 27) nor, 3 exceptions in 44, at another spell's rank after that. That is a test on Battle
-- Cry's rank, not on the slot that gained the rank.
--
-- Tooltips (150 client, "+@f1@"): CharScriptXinZhao (1.0.0.132 character script) with the tooltips of 1.0.0.150, which the 132 script does not write.
-- Three Talon Strike: Riot's 1.0.0.151 replays (Xin Zhao's Q slot) carry 20% of his total attack damage (the wiki of 05/11/2012: "+20% AD").
-- Crescent Sweep: "(+@f1@)" is 100% of his bonus attack damage (replays and wiki agree; XenZhaoParry deals the same).
Patches = {
  { Global = "CharOnLevelUpSpellBuildingBlocks", Function = "BBIf", Where = { Src1Var = "Slot", Value2 = 1 },
    Before = { { Function = BBGetSlotSpellInfo, Params = { DestVar = "BattleCryLevel", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION,
      SlotType = SpellSlots, OwnerVar = "Owner", Function = GetSlotSpellLevel } } },
    Set = { Src1Var = "BattleCryLevel" } },
  { Global = "CharOnResurrectBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "XenZhaoPuncture" }, Set = { BuffType = BUFF_Aura } },
  { Global = "UpdateSelfBuffActionsBuildingBlocks", Append = {
    { Function = BBGetTotalAttackDamage, Params = { TargetVar = "Owner", DestVar = "TotalAD" } },
    { Function = BBMath, Params = { Src1Var = "TotalAD", Src1Value = 0, Src2Value = 0.2, MathOp = MO_MULTIPLY, DestVar = "TalonBonus" } },
    { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "TalonBonus", Index = 1, SlotNumber = 0, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
    { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "BonusAD" } },
    { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "BonusAD", Index = 1, SlotNumber = 3, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
    } },
}
