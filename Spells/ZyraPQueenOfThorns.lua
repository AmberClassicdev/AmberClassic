-- Zyra, Rise of the Thorns: her plant form, the zombie life ZyraPassiveDeathDisplay starts (see it for the sources). NOT RETAIL: written
-- for Amberline. For the buff's 8 s she stands where she fell, out of reach, and her four ability slots hold the thorn
-- (ZyraPassiveDeathManager; ZyraPassiveDeathManagerFire, the record with zyra_passive_plant_mis_fire.troy, for Wildfire Zyra, skin 1, whose
-- particles are the _hellvine ones). The slots open 2 s after her death (the tooltip's "After 2 seconds"). One thorn: firing it closes the
-- four slots, and the life ends 1 s later (ZyraPQueenOfThornsCD); unfired, it ends with the buff. The end forces her dead (BBForceDead,
-- as KogMawIcathianSurprise does) and gives her spells back with what is left of their cooldowns.
-- Reconstruction, no 2012 source: what her body plays (the Death clip held from 2.25 s, Idle1 played as Underground), the hidden health
-- bar and the 1 s after the thorn follow the 4.14 traffic the RiotZed 4.17 kit records (git.riotzed.com/RiotZed/server-public, MIT,
-- content/kits/authored/zyra.lua); the 150 blend file has the Death and Underground clips. A slot she has not learned cannot fire the thorn.
-- Her plant form's model (owner, 20 December 2026: "le passif de zyra qui n'a pas de modèle", then "on a pas l'animation bourgeon > plante"):
-- the seed (ZyraPQueenOfThornsSpawn.lua) and the Vengeful Plant (ZyraVengefulPlant.lua), as Riot's 1.0.0.152 server drew them (replay
-- 73f62efa, two deaths of Zyra's; 152 uses the 150 protocol and no patch from 150 to 152 touches Zyra): the plant (a ZyraThornPlant,
-- scale 1.25) comes up 1.54-1.56 s after her death and plays its "up" clip (no blend, 1 s), turns to the thorn's aim as it is cast, plays
-- Attack1 as it fires, is stopped and plays its Death clip (locked, no blend) as the form ends, and stays until she respawns.
OnBuffActivateBuildingBlocks = {
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Start", SrcVar = "Now" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "NextPause", SrcValue = 2.25 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "ZyraThornFired", SrcValue = 0 } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellCooldownTime, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 0, DestVar = "Cooldown0", DestVarTable = "InstanceVars" } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellCooldownTime, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 1, DestVar = "Cooldown1", DestVarTable = "InstanceVars" } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellCooldownTime, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 2, DestVar = "Cooldown2", DestVarTable = "InstanceVars" } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellCooldownTime, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "Cooldown3", DestVarTable = "InstanceVars" } },
  { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "SkinID" } },
  { Function = BBIf, Params = { Src1Var = "SkinID", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetSpell, Params = { TargetVar = "Owner", SlotBook = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 0, SpellName = "ZyraPassiveDeathManagerFire" } },
    { Function = BBSetSpell, Params = { TargetVar = "Owner", SlotBook = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 1, SpellName = "ZyraPassiveDeathManagerFire" } },
    { Function = BBSetSpell, Params = { TargetVar = "Owner", SlotBook = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 2, SpellName = "ZyraPassiveDeathManagerFire" } },
    { Function = BBSetSpell, Params = { TargetVar = "Owner", SlotBook = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 3, SpellName = "ZyraPassiveDeathManagerFire" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSetSpell, Params = { TargetVar = "Owner", SlotBook = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 0, SpellName = "ZyraPassiveDeathManager" } },
    { Function = BBSetSpell, Params = { TargetVar = "Owner", SlotBook = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 1, SpellName = "ZyraPassiveDeathManager" } },
    { Function = BBSetSpell, Params = { TargetVar = "Owner", SlotBook = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 2, SpellName = "ZyraPassiveDeathManager" } },
    { Function = BBSetSpell, Params = { TargetVar = "Owner", SlotBook = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 3, SpellName = "ZyraPassiveDeathManager" } },
  } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 0, Src = 2, BroadcastEvent = false } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 1, Src = 2, BroadcastEvent = false } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 2, Src = 2, BroadcastEvent = false } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 3, Src = 2, BroadcastEvent = false } },
  { Function = BBSetStatus, Params = { Status = SetTargetable, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetInvulnerable, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = false } },
  { Function = BBShowHealthBar, Params = { UnitVar = "Owner", Show = false } },
  { Function = BBPlayAnimation, Params = { AnimationName = "Death", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = true } },
  { Function = BBOverrideAnimation, Params = { OwnerVar = "Owner", ToOverrideAnim = "Idle1", OverrideAnim = "Underground" } },
  -- What the player sees of the form: her body fades out over 1.75 s while a seed (ZyraPQueenOfThornsSpawn) takes her place and grows the
  -- Vengeful Plant. The fade is lifted when she comes back (ZyraPassiveDeathDisplay's BuffOnResurrect).
  { Function = BBPushCharacterFade, Params = { TargetVar = "Owner", FadeAmount = 0, fadeTime = 1.75, IDVar = "ZyraFadeID", IDVarTable = "CharVars" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "ZyraFaded", SrcValue = 1 } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "DeathPos" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "DeathPos", SrcVar = "DeathPos" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "ZyraPlantUp", SrcValue = 0 } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBSpawnMinion, Params = { Name = "Seed", Skin = "ZyraSeed", AiScript = "idle.lua", PosVar = "DeathPos", Team = TEAM_NEUTRAL,
      TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = true, Invulnerable = true, MagicImmune = true, IgnoreCollision = true,
      Placemarker = false, VisibilitySize = 0, DestVar = "DeathSeed", GoldRedirectTargetVar = "Owner" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "DeathSeed", SrcVar = "DeathSeed" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "DeathSeed", AttackerVar = "Owner", BuffName = "ZyraPQueenOfThornsSpawn",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 8.06,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Var = "Start", Src2VarTable = "InstanceVars", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Elapsed" } },
  { Function = BBIf, Params = { Src1Var = "Elapsed", Src2Var = "NextPause", Src2VarTable = "InstanceVars", CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBPauseAnimation, Params = { UnitVar = "Owner", Pause = true } },
    { Function = BBMath, Params = { Src1Var = "NextPause", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Value = 1, MathOp = MO_ADD, DestVarTable = "InstanceVars", DestVar = "NextPause" } },
  } },
  -- The Vengeful Plant comes up out of the seed (Riot 152: 1.540 and 1.559 s after the death): at the first update from 1.5 s on.
  { Function = BBIf, Params = { Src1Var = "ZyraPlantUp", Src1VarTable = "CharVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Elapsed", Value2 = 1.5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "PlantPos", SrcVar = "DeathPos", SrcVarTable = "InstanceVars" } },
      { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
      { Function = BBSpawnMinion, Params = { Name = "VengefulPlant", Skin = "ZyraThornPlant", AiScript = "idle.lua", PosVar = "PlantPos",
          Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = true, Invulnerable = true, MagicImmune = true,
          IgnoreCollision = true, Placemarker = false, VisibilitySize = 0, DestVar = "Plant", GoldRedirectTargetVar = "Owner" } },
      { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "ZyraVengefulPlant", SrcVar = "Plant" } },
      { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "ZyraPlantUp", SrcValue = 1 } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Plant", AttackerVar = "Owner", BuffName = "ZyraVengefulPlant",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000,
          BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
      { Function = BBPlayAnimation, Params = { AnimationName = "up", ScaleTime = 1, TargetVar = "Plant", Loop = false, Blend = false, Lock = false } },
      -- NOT RETAIL (Riot keeps the seed 8 s): the bud opens (Death2) and its work is done when the plant is up, so it ends here. Wanted by the
      -- project owner after a test; the Champion Spotlight shows the open plant and no bud.
      { Function = BBSetVarInTable, Params = { DestVar = "Seed", SrcVar = "DeathSeed", SrcVarTable = "InstanceVars" } },
      { Function = BBSpellBuffRemove, Params = { TargetVar = "Seed", AttackerVar = "Owner", BuffName = "ZyraPQueenOfThornsSpawn", ResetDuration = 0 } },
    } },
  } },
}
-- Riot 152: a FaceDirection (0x4D) on the plant toward the thorn's aim, in the frame of Zyra's CastSpellAns.
BuffOnSpellCastBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "ZyraPlantUp", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Plant", SrcVar = "ZyraVengefulPlant", SrcVarTable = "CharVars" } },
    { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
    { Function = BBFaceDirection, Params = { TargetVar = "Plant", LocationVar = "TargetPos" } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBOverrideAnimation, Params = { OwnerVar = "Owner", ToOverrideAnim = "Death", OverrideAnim = "Underground" } },
  -- Riot 152, the same frame: the plant's clip is stopped (0x28, flags 3) and its Death clip played, locked, without blend. It stays (and its
  -- buff pauses the clip) until she respawns.
  { Function = BBIf, Params = { Src1Var = "ZyraPlantUp", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Plant", SrcVar = "ZyraVengefulPlant", SrcVarTable = "CharVars" } },
    { Function = BBUnlockAnimation, Params = { OwnerVar = "Plant", Blend = false } },
    { Function = BBPlayAnimation, Params = { AnimationName = "Death", ScaleTime = 0, TargetVar = "Plant", Loop = false, Blend = false, Lock = true } },
  } },
  { Function = BBForceDead, Params = { OwnerVar = "Owner" } },
  { Function = BBShowHealthBar, Params = { UnitVar = "Owner", Show = true } },
  { Function = BBPauseAnimation, Params = { UnitVar = "Owner", Pause = false } },
  { Function = BBSetSpell, Params = { TargetVar = "Owner", SlotBook = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 0, SpellName = "ZyraQFissure" } },
  { Function = BBSetSpell, Params = { TargetVar = "Owner", SlotBook = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 1, SpellName = "ZyraSeed" } },
  { Function = BBSetSpell, Params = { TargetVar = "Owner", SlotBook = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 2, SpellName = "ZyraGraspingRoots" } },
  { Function = BBSetSpell, Params = { TargetVar = "Owner", SlotBook = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 3, SpellName = "ZyraBrambleZone" } },
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Var = "Start", Src2VarTable = "InstanceVars", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Elapsed" } },
  { Function = BBMath, Params = { Src1Var = "Cooldown0", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Var = "Elapsed", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Left" } },
  { Function = BBMath, Params = { Src1Var = "Left", Src1Value = 0, Src2Value = 0, MathOp = MO_MAX, DestVar = "Left" } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 0, Src = 0, SrcVar = "Left", BroadcastEvent = false } },
  { Function = BBMath, Params = { Src1Var = "Cooldown1", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Var = "Elapsed", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Left" } },
  { Function = BBMath, Params = { Src1Var = "Left", Src1Value = 0, Src2Value = 0, MathOp = MO_MAX, DestVar = "Left" } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 1, Src = 0, SrcVar = "Left", BroadcastEvent = false } },
  { Function = BBMath, Params = { Src1Var = "Cooldown2", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Var = "Elapsed", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Left" } },
  { Function = BBMath, Params = { Src1Var = "Left", Src1Value = 0, Src2Value = 0, MathOp = MO_MAX, DestVar = "Left" } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 2, Src = 0, SrcVar = "Left", BroadcastEvent = false } },
  { Function = BBMath, Params = { Src1Var = "Cooldown3", Src1VarTable = "InstanceVars", Src1Value = 0, Src2Var = "Elapsed", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Left" } },
  { Function = BBMath, Params = { Src1Var = "Left", Src1Value = 0, Src2Value = 0, MathOp = MO_MAX, DestVar = "Left" } },
  { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 3, Src = 0, SrcVar = "Left", BroadcastEvent = false } },
  { Function = BBClearOverrideAnimation, Params = { OwnerVar = "Owner", ToOverrideAnim = "Idle1" } },
  { Function = BBSetStatus, Params = { Status = SetTargetable, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetStatus, Params = { Status = SetInvulnerable, TargetVar = "Owner", SrcValue = false } },
  { Function = BBSetStatus, Params = { Status = SetCanMove, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetStatus, Params = { Status = SetCanAttack, TargetVar = "Owner", SrcValue = true } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "ZyraThornFired", SrcValue = 0 } },
}
