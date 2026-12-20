-- NOT RETAIL. BurningAgony, Dr. Mundo's W (1.0.0.132 script) with three later changes. Its damage and crowd control reduction numbers are rows
-- of BbScriptOverrides.Line150.AtoI.cs.
-- 1. Patch notes 1.0.0.139: "Now has a short cooldown upon activation to avoid accidental disabling." Riot's 1.0.0.150 server sends a
--    SetCooldown of 0.5 s for the slot with the cast that turns it on (150/replays: 97 of the 143 casts that add the buff, none of the 126
--    that remove it; the cast's own cooldown is 0 when turning on and the record's 4 s when turning off, as the 132 script already does).
-- 2. Patch notes 1.0.0.139: "Fixed a bug where it was reducing the duration of blinds and silences by more than intended." The 132 script
--    multiplies those two durations by PercentReduction, a variable it never sets, where the other types use DurationMod.
-- 3. Patch notes 1.0.0.142: "Burning Agony can now be turned off at low amounts of health." The 132 script refuses the cast under the
--    health cost whether the spell is on or off. How Riot wrote the change is not known; here the cast is allowed while the buff is on.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Blocks = {
    { Function = "Matched" },
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
        SlotNumber = 1, Src = 0.5, BroadcastEvent = false } },
  } },
  { Global = "BuffOnAllowAddBuildingBlocks", Function = "BBMath", Where = { Src2Var = "PercentReduction" }, Count = 2,
    Set = { Src2Var = "DurationMod" } },
  { Global = "CanCastBuildingBlocks", Append = {
    { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "BurningAgony" }, SubBlocks = {
      { Function = BBSetReturnValue, Params = { SrcValue = true } },
    } },
  } },
}
