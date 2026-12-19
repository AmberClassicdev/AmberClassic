-- NOT RETAIL. InfernalGuardianBurning (1.0.0.132 script: the buff on Tibbers for his 45 s, Attacker = Annie) for the 1.0.0.141 change
-- "Reactivating the ability while Tibbers is active now allows you to control your pet, similar to Alt+Right Clicking"
-- (Infernal Guardian; patch notes V1.0.0.141, riftpatchnotes.com). The 1.0.0.150 client has InfernalGuardianGuide and preloads it from InfernalGuardian; its code is not in the client. While Tibbers
-- lives, Annie's R slot holds InfernalGuardianGuide and CharVars.GuidedPet names him; when the buff ends (he dies or his time is up), the
-- slot is InfernalGuardian again with the R cooldown that was left, less the time he lived, and InfernalGuardianTimer (the 150 file's
-- SpellToggleSlot 4, the R drawn as toggled on) ends with him. Same steps as Shaco's HallucinateFull.lua and MordekaiserCOTGPetBuff2.lua.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Append = {
    { Function = BBSetVarInTable, Params = { DestVar = "GuidedPet", DestVarTable = "CharVars", SrcVar = "Owner" } },
    { Function = BBGetSlotSpellInfo, Params = { DestVar = "TibbersCooldown", SpellSlotValue = 3, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Attacker", Function = GetSlotSpellCooldownTime } },
    { Function = BBSetVarInTable, Params = { DestVar = "TibbersCooldown", DestVarTable = "InstanceVars", SrcVar = "TibbersCooldown" } },
    { Function = BBGetGameTime, Params = { SecondsVar = "TibbersCast", SecondsVarTable = "InstanceVars" } },
    { Function = BBSetSpell, Params = { SlotNumber = 3, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "InfernalGuardianGuide",
      TargetVar = "Attacker" } },
  } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
    { Function = BBSetSpell, Params = { SlotNumber = 3, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "InfernalGuardian",
      TargetVar = "Attacker" } },
    { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
    { Function = BBMath, Params = { Src1Var = "Now", Src2Var = "TibbersCast", Src2VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0,
      DestVar = "Elapsed", MathOp = MO_SUBTRACT } },
    { Function = BBMath, Params = { Src1Var = "TibbersCooldown", Src1VarTable = "InstanceVars", Src2Var = "Elapsed", Src1Value = 0, Src2Value = 0,
      DestVar = "Cooldown", MathOp = MO_SUBTRACT } },
    { Function = BBMath, Params = { Src1Var = "Cooldown", Src1Value = 0, Src2Value = 0, DestVar = "Cooldown", MathOp = MO_MAX } },
    { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0, SrcVar = "Cooldown", SlotNumber = 3, SlotType = SpellSlots,
      SpellbookType = SPELLBOOK_CHAMPION, OwnerVar = "Attacker", BroadcastEvent = false } },
    { Function = BBSpellBuffRemove, Params = { TargetVar = "Attacker", AttackerVar = "Attacker", BuffName = "InfernalGuardianTimer", ResetDuration = 0 } },
  } },
}
