-- NOT RETAIL. XenZhaoThrust (1.0.0.132 script: strike 1 of Three Talon Strike) with the 1.0.0.143 rework (notes of patch 1.0.0.143; Xin Zhao's
-- patch history on the League of Legends wiki, V1.0.0.143 "AD ratio increased to 120% AD from 100% AD"; his wiki page of October 2012:
-- "15 / 30 / 45 / 60 / 75 (+ 20% AD)" bonus per strike, "reduce his other abilities' cooldowns by 1 second each"; 150 tooltip
-- game_spell_tooltip_XenZhaoComboTarget): the strike adds 20% of his total attack damage, which a critical strike does not double (V1.0.0.148
-- fixed "bonus damage critically striking"), and takes 1 second off Battle Cry, Audacious Charge and Crescent Sweep.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBApplyDamage", Where = { DamageVar = "Combo1Damage" },
    Before = {
      { Function = BBMath, Params = { Src1Var = "AttackDmg", Src1Value = 0, Src2Value = 0.2, DestVar = "ComboRatioDamage", MathOp = MO_MULTIPLY } },
      { Function = BBMath, Params = { Src1Var = "Combo1Damage", Src2Var = "ComboRatioDamage", Src1Value = 0, Src2Value = 0, DestVar = "Combo1Damage", MathOp = MO_ADD } },
    } },
  { Global = "TargetExecuteBuildingBlocks", Append = {
    { Function = BBGetSlotSpellInfo, Params = { DestVar = "OtherCooldown", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellCooldownTime } },
    { Function = BBMath, Params = { Src1Var = "OtherCooldown", Src1Value = 0, Src2Value = 1, DestVar = "OtherCooldown", MathOp = MO_SUBTRACT } },
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SrcVar = "OtherCooldown", SlotNumber = 1, SlotType = SpellSlots,
      SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = false } },
    { Function = BBGetSlotSpellInfo, Params = { DestVar = "OtherCooldown", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellCooldownTime } },
    { Function = BBMath, Params = { Src1Var = "OtherCooldown", Src1Value = 0, Src2Value = 1, DestVar = "OtherCooldown", MathOp = MO_SUBTRACT } },
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SrcVar = "OtherCooldown", SlotNumber = 2, SlotType = SpellSlots,
      SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = false } },
    { Function = BBGetSlotSpellInfo, Params = { DestVar = "OtherCooldown", SpellSlotValue = 3, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Owner", Function = GetSlotSpellCooldownTime } },
    { Function = BBMath, Params = { Src1Var = "OtherCooldown", Src1Value = 0, Src2Value = 1, DestVar = "OtherCooldown", MathOp = MO_SUBTRACT } },
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SrcVar = "OtherCooldown", SlotNumber = 3, SlotType = SpellSlots,
      SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Owner", BroadcastEvent = false } },
  } },
  -- The window for the second strike: Riot's BuffAdd2 of XenZhaoComboAuto carries 3.0 s (150/151 replays, 339 adds; 5 in the 1.0.0.132 script).
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "XenZhaoComboAuto" }, Set = { Duration = 3 } },
}
