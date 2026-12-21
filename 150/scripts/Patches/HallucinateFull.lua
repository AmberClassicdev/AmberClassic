-- NOT RETAIL. HallucinateFull (1.0.0.132 script: the buff on Shaco's clone, Attacker = Shaco) for the 1.0.0.141 change "Reactivating the
-- spell while the clone is active now allows you to control your pet" (Hallucinate; patch notes V1.0.0.141, League of Legends wiki). The
-- 1.0.0.150 client's file preloads HallucinateGuide from this buff; its code is not in the client. While the clone lives, Shaco's R slot
-- holds HallucinateGuide and CharVars.GuidedPet names the clone; when the buff ends, the slot is HallucinateFull again with the R cooldown that
-- was left, less the time the clone lived (the steps of MordekaiserCOTGPetBuff2.lua). BBSetSpell leaves the guide without a cooldown.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Append = {
    { Function = BBSetVarInTable, Params = { DestVar = "GuidedPet", DestVarTable = "CharVars", SrcVar = "Owner" } },
    { Function = BBGetSlotSpellInfo, Params = { DestVar = "GhostCooldown", SpellSlotValue = 3, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Attacker", Function = GetSlotSpellCooldownTime } },
    { Function = BBSetVarInTable, Params = { DestVar = "GhostCooldown", DestVarTable = "InstanceVars", SrcVar = "GhostCooldown" } },
    { Function = BBGetGameTime, Params = { SecondsVar = "GhostCast", SecondsVarTable = "InstanceVars" } },
    { Function = BBSetSpell, Params = { SlotNumber = 3, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "HallucinateGuide",
      TargetVar = "Attacker" } },
  } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
    { Function = BBSpellBuffRemove, Params = { TargetVar = "Attacker", AttackerVar = "Attacker", BuffName = "ShacoDummyCommandParticle", ResetDuration = 0 } },
    { Function = BBSetSpell, Params = { SlotNumber = 3, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "HallucinateFull",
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
  -- Riot's 1.0.0.151 replays (no 150 replay has Shaco; the 150 client ships the buff's file): while the clone carries the order mark
  -- (PetCommandParticle) Shaco carries ShacoDummyCommandParticle, a visible combat dehancer he gave himself. Reconstruction: the clone's
  -- buff looks for the mark four times a second.
  { Global = "BuffOnUpdateActionsBuildingBlocks", Append = {
    { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 0.25, TrackTimeVar = "LastMark", TrackTimeVarTable = "InstanceVars",
      ExecuteImmediately = true }, SubBlocks = {
      { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Nothing", BuffName = "PetCommandParticle" }, SubBlocks = {
        { Function = BBIfNotHasBuff, Params = { OwnerVar = "Attacker", CasterVar = "Attacker", BuffName = "ShacoDummyCommandParticle" }, SubBlocks = {
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Attacker", AttackerVar = "Attacker", BuffName = "ShacoDummyCommandParticle",
            BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 1, NumberOfStacks = 1,
            Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
        } },
      } },
      { Function = BBIfNotHasBuff, Params = { OwnerVar = "Owner", CasterVar = "Nothing", BuffName = "PetCommandParticle" }, SubBlocks = {
        { Function = BBIfHasBuff, Params = { OwnerVar = "Attacker", AttackerVar = "Attacker", BuffName = "ShacoDummyCommandParticle" }, SubBlocks = {
          { Function = BBSpellBuffRemove, Params = { TargetVar = "Attacker", AttackerVar = "Attacker", BuffName = "ShacoDummyCommandParticle", ResetDuration = 0 } },
        } },
      } },
    } },
  } },
}
