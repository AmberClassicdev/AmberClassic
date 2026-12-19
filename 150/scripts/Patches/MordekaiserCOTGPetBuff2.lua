-- NOT RETAIL. MordekaiserCOTGPetBuff2 (1.0.0.132 script: the buff on the ghost of Children of the Grave, 30 s, Attacker = Mordekaiser) for the
-- 1.0.0.141 change "Mordekaiser can now recast Children of the Grave while the ghost is active to control it" (patch notes V1.0.0.141, League
-- of Legends wiki). The 1.0.0.150 client has the spell MordekaiserCotGGuide and preloads it, with MordekaiserChildrenOfTheGrave, from this
-- buff; its code is not in the client. While the ghost lives, Mordekaiser's R slot holds MordekaiserCotGGuide (BBSetSpell, the swap Viktor's
-- 1.0.0.132 Chaos Storm makes for ViktorChaosStormGuide); when the ghost ends, the slot is MordekaiserChildrenOfTheGrave again with the R
-- cooldown that was left, less the time the ghost lived. The same order of steps is described by RiotZed's server-public
-- (content/kits/mordekaiser.lua, MIT, from 4.17 traffic); the 1.0.0.150 rule is not recovered. BBSetSpell leaves the guide without a cooldown
-- (StartCooldown 0, as the client does on its side).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Append = {
    { Function = BBGetSlotSpellInfo, Params = { DestVar = "GhostCooldown", SpellSlotValue = 3, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Attacker", Function = GetSlotSpellCooldownTime } },
    { Function = BBSetVarInTable, Params = { DestVar = "GhostCooldown", DestVarTable = "InstanceVars", SrcVar = "GhostCooldown" } },
    { Function = BBGetGameTime, Params = { SecondsVar = "GhostCast", SecondsVarTable = "InstanceVars" } },
    { Function = BBSetSpell, Params = { SlotNumber = 3, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "MordekaiserCotGGuide",
      TargetVar = "Attacker" } },
  } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
    { Function = BBSetSpell, Params = { SlotNumber = 3, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "MordekaiserChildrenOfTheGrave",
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
