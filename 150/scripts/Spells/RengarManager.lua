-- Rengar: the glow of full Ferocity. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Hidden, on Rengar for the whole game (CharScriptRengar.lua; the 1.0.0.150 character script preloads RengarManager, whose stub preloads
-- RengarPassiveMax.troy: Rengar_Passive_Knife_Ready, Zap emitters and the RengarManager buffactivate sound). While Ferocity is at five the
-- effect shows, and it goes when the empowered ability spends it.
-- Choice from Riot's 4.17 server (RiotZed kit.rengar.ferocity-traffic: its successor effect on BUFFBONE_GLB_WEAPON_1 and on L_Hand, created
-- when Ferocity reached five and killed in the frame of the empowered cast): the same two bones, the 150 skeleton has both.
-- Empowered icons, as Riot's 1.0.0.151 servers sent them (16 spectator replays with Rengar; the 1.0.0.150 spell records already carry the
-- second icon, InventoryIcon2 RengarQReg/WReg/EReg, and the 151 notes change nothing on Rengar): every 0.25 s below five Ferocity, icon
-- byte 0 on Q, W and E (ChangeSlotSpellData type 3, ranked or not); the tick Ferocity reaches five, icon byte 1 on the ranked ones and a
-- 0.25 s cooldown on the three, whatever was left on them; a slot ranked while full gets byte 1 again. The cast that spends Ferocity
-- resets the icons in the same frame and gives each basic ability back what was left of its cooldown (CharScriptRengar.lua). Wiki
-- 13/11/2012 (Rengar): the two sets do not share cooldowns, the basic ones keep counting down, the empowered ones have no cooldown.
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetPAROrHealth, Params = { DestVar = "Ferocity", OwnerVar = "Owner", Function = GetPAR, PARType = PAR_OTHER } },
  { Function = BBSetVarInTable, Params = { DestVar = "Full", SrcValue = 0 } },
  { Function = BBIf, Params = { Src1Var = "Ferocity", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Full", SrcValue = 1 } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Full", Src2Var = "Shown", Src2VarTable = "InstanceVars", CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Shown", DestVarTable = "InstanceVars", SrcVar = "Full" } },
    { Function = BBIf, Params = { Src1Var = "Full", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "RengarPassiveMax.troy", BoneName = "Buffbone_Glb_Weapon_1",
          Flags = 0, EffectIDVar = "Weapon", EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing",
          SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10,
          SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "RengarPassiveMax.troy", BoneName = "L_Hand",
          Flags = 0, EffectIDVar = "Hand", EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing",
          SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10,
          SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Weapon", EffectIDVarTable = "InstanceVars" } },
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Hand", EffectIDVarTable = "InstanceVars" } },
    } },
  } },
  -- Empowered icons (see the header).
  { Function = BBIf, Params = { Src1Var = "Ferocity", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Entering", SrcValue = 0 } },
    { Function = BBIf, Params = { Src1Var = "IconFull", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Entering", SrcValue = 1 } },
      { Function = BBSetVarInTable, Params = { DestVar = "IconFull", DestVarTable = "InstanceVars", SrcValue = 1 } },
      { Function = BBSetVarInTable, Params = { DestVar = "BasicSaved", DestVarTable = "CharVars", SrcValue = 1 } },
      { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
    } },
    { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
        OwnerVar = "Owner", Function = GetSlotSpellLevel } },
    { Function = BBIf, Params = { Src1Var = "Entering", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBGetSlotSpellInfo, Params = { DestVar = "Left", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
          OwnerVar = "Owner", Function = GetSlotSpellCooldownTime } },
      { Function = BBMath, Params = { Src1Var = "Now", Src2Var = "Left", Src1Value = 0, Src2Value = 0, DestVar = "BasicReady0", DestVarTable = "CharVars",
          MathOp = MO_ADD } },
      { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0.25, SlotNumber = 0, SlotType = SpellSlots, SpellbookType = SPELLBOOK_CHAMPION,
          OwnerVar = "Owner", BroadcastEvent = false } },
    } },
    { Function = BBIf, Params = { Src1Var = "Level", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Level", Src2Var = "IconLevel0", Src2VarTable = "InstanceVars", CompareOp = CO_NOT_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "IconLevel0", DestVarTable = "InstanceVars", SrcVar = "Level" } },
        { Function = BBSetSlotSpellIcon, Params = { OwnerVar = "Owner", SlotType = SpellSlots, SlotNumber = 0, SpellbookType = SPELLBOOK_CHAMPION,
            IconIndex = 2 } },
      } },
    } },
    { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
        OwnerVar = "Owner", Function = GetSlotSpellLevel } },
    { Function = BBIf, Params = { Src1Var = "Entering", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBGetSlotSpellInfo, Params = { DestVar = "Left", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
          OwnerVar = "Owner", Function = GetSlotSpellCooldownTime } },
      { Function = BBMath, Params = { Src1Var = "Now", Src2Var = "Left", Src1Value = 0, Src2Value = 0, DestVar = "BasicReady1", DestVarTable = "CharVars",
          MathOp = MO_ADD } },
      { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0.25, SlotNumber = 1, SlotType = SpellSlots, SpellbookType = SPELLBOOK_CHAMPION,
          OwnerVar = "Owner", BroadcastEvent = false } },
    } },
    { Function = BBIf, Params = { Src1Var = "Level", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Level", Src2Var = "IconLevel1", Src2VarTable = "InstanceVars", CompareOp = CO_NOT_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "IconLevel1", DestVarTable = "InstanceVars", SrcVar = "Level" } },
        { Function = BBSetSlotSpellIcon, Params = { OwnerVar = "Owner", SlotType = SpellSlots, SlotNumber = 1, SpellbookType = SPELLBOOK_CHAMPION,
            IconIndex = 2 } },
      } },
    } },
    { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
        OwnerVar = "Owner", Function = GetSlotSpellLevel } },
    { Function = BBIf, Params = { Src1Var = "Entering", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBGetSlotSpellInfo, Params = { DestVar = "Left", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
          OwnerVar = "Owner", Function = GetSlotSpellCooldownTime } },
      { Function = BBMath, Params = { Src1Var = "Now", Src2Var = "Left", Src1Value = 0, Src2Value = 0, DestVar = "BasicReady2", DestVarTable = "CharVars",
          MathOp = MO_ADD } },
      { Function = BBSetSlotSpellCooldownTimeVer2, Params = { Src = 0.25, SlotNumber = 2, SlotType = SpellSlots, SpellbookType = SPELLBOOK_CHAMPION,
          OwnerVar = "Owner", BroadcastEvent = false } },
    } },
    { Function = BBIf, Params = { Src1Var = "Level", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Level", Src2Var = "IconLevel2", Src2VarTable = "InstanceVars", CompareOp = CO_NOT_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "IconLevel2", DestVarTable = "InstanceVars", SrcVar = "Level" } },
        { Function = BBSetSlotSpellIcon, Params = { OwnerVar = "Owner", SlotType = SpellSlots, SlotNumber = 2, SpellbookType = SPELLBOOK_CHAMPION,
            IconIndex = 2 } },
      } },
    } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "IconFull", DestVarTable = "InstanceVars", SrcValue = 0 } },
    { Function = BBSetSlotSpellIcon, Params = { OwnerVar = "Owner", SlotType = SpellSlots, SlotNumber = 0, SpellbookType = SPELLBOOK_CHAMPION,
        IconIndex = 1 } },
    { Function = BBSetVarInTable, Params = { DestVar = "IconLevel0", DestVarTable = "InstanceVars", SrcValue = 0 } },
    { Function = BBSetSlotSpellIcon, Params = { OwnerVar = "Owner", SlotType = SpellSlots, SlotNumber = 1, SpellbookType = SPELLBOOK_CHAMPION,
        IconIndex = 1 } },
    { Function = BBSetVarInTable, Params = { DestVar = "IconLevel1", DestVarTable = "InstanceVars", SrcValue = 0 } },
    { Function = BBSetSlotSpellIcon, Params = { OwnerVar = "Owner", SlotType = SpellSlots, SlotNumber = 2, SpellbookType = SPELLBOOK_CHAMPION,
        IconIndex = 1 } },
    { Function = BBSetVarInTable, Params = { DestVar = "IconLevel2", DestVarTable = "InstanceVars", SrcValue = 0 } },
  } },
}
-- Savagery's own swing. As an attack starts while RengarQBuff is on him, Riot's servers swap his attack clips (Attack1, Attack2, Attack3 and
-- Crit, one SetAnimStates 0x68 each, sent before the attack) for Spell1, or for Spell1_Long when the gap between the two bodies is 50 or
-- more; the next attack or leap takes the swap away first. One 1.0.0.150 replay and eleven of 1.0.0.151 agree: 899 of 899
-- attacks started under RengarQBuff carry the swap, none of the 4 attacks and leaps left with only the 6 s Internal buff does, and the
-- 50 splits all 314 standing attacks whose target size is known. Plain and empowered casts are the same. Both his blend files (Rengar,
-- HunterRengar) have the two clips. The leap sends its own (RengarNewPassiveBuffDash.lua); its landing hit sends nothing, so it is left out.
BuffOnPreAttackBuildingBlocks = {
  { Function = BBIfNotHasBuff, Params = { OwnerVar = "Owner", CasterVar = "Owner", BuffName = "RengarNewPassiveBuffDash" }, SubBlocks = {
    { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Attack1", OwnerVar = "Owner" } },
    { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Attack2", OwnerVar = "Owner" } },
    { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Attack3", OwnerVar = "Owner" } },
    { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Crit", OwnerVar = "Owner" } },
    { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "RengarQBuff" }, SubBlocks = {
      { Function = BBDistanceBetweenObjects, Params = { DestVar = "Gap", ObjectVar1 = "Owner", ObjectVar2 = "Target" } },
      { Function = BBIf, Params = { Src1Var = "Gap", Value2 = 50, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Attack1", OverrideAnim = "Spell1_Long", OwnerVar = "Owner" } },
        { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Attack2", OverrideAnim = "Spell1_Long", OwnerVar = "Owner" } },
        { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Attack3", OverrideAnim = "Spell1_Long", OwnerVar = "Owner" } },
        { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Crit", OverrideAnim = "Spell1_Long", OwnerVar = "Owner" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Attack1", OverrideAnim = "Spell1", OwnerVar = "Owner" } },
        { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Attack2", OverrideAnim = "Spell1", OwnerVar = "Owner" } },
        { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Attack3", OverrideAnim = "Spell1", OwnerVar = "Owner" } },
        { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Crit", OverrideAnim = "Spell1", OwnerVar = "Owner" } },
      } },
    } },
  } },
}
OnBuffActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Shown", DestVarTable = "InstanceVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "IconFull", DestVarTable = "InstanceVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "IconLevel0", DestVarTable = "InstanceVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "IconLevel1", DestVarTable = "InstanceVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "IconLevel2", DestVarTable = "InstanceVars", SrcValue = 0 } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Weapon", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Hand", EffectIDVarTable = "InstanceVars" } },
}
