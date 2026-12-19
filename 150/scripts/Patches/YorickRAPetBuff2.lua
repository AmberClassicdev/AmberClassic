-- NOT RETAIL. YorickRAPetBuff2 (1.0.0.132 script: the buff on Yorick's ghoul, Attacker = Yorick) for the 1.0.0.141 change "Reactivating the
-- spell while the ghoul is active now allows you to control your pet" (Omen of Death; patch notes V1.0.0.141, League of Legends wiki). The
-- 1.0.0.150 client's file preloads YorickReviveAllyGuide from this buff; its code is not in the client. While the ghoul lives, Yorick's R slot
-- holds YorickReviveAllyGuide and CharVars.GuidedPet names the ghoul; when the buff ends, the slot is YorickReviveAlly again with the R cooldown that
-- was left, less the time the ghoul lived (the steps of MordekaiserCOTGPetBuff2.lua). BBSetSpell leaves the guide without a cooldown.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Append = {
    { Function = BBSetVarInTable, Params = { DestVar = "GuidedPet", DestVarTable = "CharVars", SrcVar = "Owner" } },
    { Function = BBGetSlotSpellInfo, Params = { DestVar = "GhostCooldown", SpellSlotValue = 3, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Attacker", Function = GetSlotSpellCooldownTime } },
    { Function = BBSetVarInTable, Params = { DestVar = "GhostCooldown", DestVarTable = "InstanceVars", SrcVar = "GhostCooldown" } },
    { Function = BBGetGameTime, Params = { SecondsVar = "GhostCast", SecondsVarTable = "InstanceVars" } },
    { Function = BBSetSpell, Params = { SlotNumber = 3, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "YorickReviveAllyGuide",
      TargetVar = "Attacker" } },
  } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
    { Function = BBSetSpell, Params = { SlotNumber = 3, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "YorickReviveAlly",
      TargetVar = "Attacker" } },
    { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
    { Function = BBMath, Params = { Src1Var = "Now", Src2Var = "GhostCast", Src2VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0,
      DestVar = "Elapsed", MathOp = MO_SUBTRACT } },
    { Function = BBMath, Params = { Src1Var = "GhostCooldown", Src1VarTable = "InstanceVars", Src2Var = "Elapsed", Src1Value = 0, Src2Value = 0,
      DestVar = "Cooldown", MathOp = MO_SUBTRACT } },
    { Function = BBMath, Params = { Src1Var = "Cooldown", Src1Value = 0, Src2Value = 0, DestVar = "Cooldown", MathOp = MO_MAX } },
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SrcVar = "Cooldown", SlotNumber = 3, SlotType = SpellSlots,
      SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Attacker", BroadcastEvent = false } },
  } },
}
