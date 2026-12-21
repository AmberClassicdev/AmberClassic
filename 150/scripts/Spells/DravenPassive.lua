-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Wicked Blades: the passive icon. The bleed is CharScriptDraven's (DravenDot).

-- It also draws the Spinning Axes in hand, from the number of DravenSpinningAttack stacks: the first axe spins in the right hand
-- (spell1_spin_right), a second in the left (spell1_spin_left, ended by spell1_spin_left_stop), each with draven_q_buf.troy on the hand (target bone weapon_b1, as Riot's traffic: 734 of 734),
-- and Draven runs and stands with one arm or both arms out (run_Rarm_out, idle1_Rarm_out, run_BothArms, idle1_BothArms). All these clips
-- are in the 150 Draven_Base.blnd; when each is played follows the RiotZed 4.17 kit's captured traffic (the 150 server's own calls are
-- not in the client). Flags as in Riot's traffic (1.0.0.151 replays, Draven unchanged in 151): the spin clips loop (0x01). The left axe
-- also carries DravenSpinningLeft (CombatEnchancer, 5.75 s, added with spell1_spin_left in that traffic, 72 of 72).
-- While an axe is in hand the attack is one of the four Spinning Axe attack spells of the 150 client, each with its clip and its hand in
-- its own record: DravenSpinningAttack (Attack1, R_hand) and DravenSpinningAttackCrit (Crit, R_hand) with one axe, DravenSpinningAttack2
-- (Attack2, L_hand) and DravenSpinningAttack2Crit (Crit_Left, L_hand) with two. Draven's record has slots for the right-hand pair only
-- (ExtraSpell3 and ExtraSpell5), so the left-hand pair is named into the same two slots (BBSetSpell). That the left axe leaves first when
-- both hands are full is the RiotZed 4.17 kit's reading (no 2012 source).
OnBuffActivateBuildingBlocks = {
  -- Without an axe in hand the attack is DravenAttackP_R / DravenAttackP_L (and DravenAttackP_RC for a critical strike), as Riot's server did
  -- (1.0.0.151 replays, Draven unchanged in 151: it renamed one extra slot to DravenAttackP_L or _R before each swing and launched that
  -- spell's missile). DravenBasicAttack in the 150 data is a copy of Sivir's. Reconstruction: the hand alternates here (Riot's pick looks random).
  { Function = BBSetSpell, Params = { SlotNumber = 2, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DravenAttackP_R", TargetVar = "Owner" } },
  { Function = BBSetSpell, Params = { SlotNumber = 4, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DravenAttackP_RC", TargetVar = "Owner" } },
  { Function = BBOverrideAutoAttack, Params = { OwnerVar = "Owner", SlotType = ExtraSlots, SpellSlot = 2, CriticalSpellSlot = 4, CancelAttack = false, AutoAttackSpellLevel = 1 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "ShownAxes", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RecallSoundAt", SrcValue = 0 } },
}
-- The recall's sound: the 150 DravenPassive preloads draven_recall_sound.troy and its Soul Reaper variant, and Riot's server sent the base one
-- on Draven 0.50-0.76 s after each Recall cast answer (1.0.0.151 replays, 29 recalls, bound to and aimed at Draven). Sent here at the first
-- update 0.5 s after the cast while the Recall buff is still on him (a recall broken sooner shows none: a choice, Riot's rule is not known);
-- the _reaper variant for skin 1 is a choice too (no replay of the skin).
BuffOnSpellCastBuildingBlocks = {
  { Function = BBGetCastInfo, Params = { DestVar = "SpellName", Info = GetSpellName } },
  { Function = BBIf, Params = { Src1Var = "SpellName", Value2 = "recall", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
    { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Value = 0.5, MathOp = MO_ADD, DestVarTable = "CharVars", DestVar = "RecallSoundAt" } },
  } },
}
BuffOnUpdateActionsBuildingBlocks = {
  -- Wicked Blades' tooltip (Riot's replays, Draven's buff slot 2): @f1@ = 30 + 4 x level, the bleed's total (CharScriptDraven), @f2@ = its 4 seconds.
  { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "TipLevel" } },
  { Function = BBMath, Params = { Src1Var = "TipLevel", Src1Value = 0, Src2Value = 4, MathOp = MO_MULTIPLY, DestVar = "TipBleed" } },
  { Function = BBMath, Params = { Src1Var = "TipBleed", Src1Value = 0, Src2Value = 30, MathOp = MO_ADD, DestVar = "TipBleed" } },
  { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "TipBleed", Index = 1 } },
  { Function = BBSetBuffToolTipVar, Params = { Value = 4, Index = 2 } },
  { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "RecallSoundAt", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
    { Function = BBIf, Params = { Src1Var = "Now", Src2VarTable = "CharVars", Src2Var = "RecallSoundAt", CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RecallSoundAt", SrcValue = 0 } },
      { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Nothing", BuffName = "Recall" }, SubBlocks = {
        { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "DravenSkin" } },
        { Function = BBIf, Params = { Src1Var = "DravenSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "draven_recall_sound_reaper.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "draven_recall_sound.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
        } },
      } },
    } },
  } },
  { Function = BBGetBuffCountFromCaster, Params = { DestVar = "Count", TargetVar = "Owner", CasterVar = "Owner", BuffName = "DravenSpinningAttack" } },
  { Function = BBIf, Params = { Src1Var = "Count", Src2VarTable = "CharVars", Src2Var = "ShownAxes", CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "ShownAxes", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBPlayAnimation, Params = { AnimationName = "spell1_spin_right", ScaleTime = 0, TargetVar = "Owner", Loop = true, Blend = true, Lock = false } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "draven_q_buf.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "R_Hand", TargetBoneName = "weapon_b1", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "AxeRight", EffectIDVarTable = "CharVars" } },
    } },
    { Function = BBIf, Params = { Src1Var = "Count", Value2 = 2, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DravenSpinningLeft", IsHiddenOnClient = true, BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_CombatEnchancer, Duration = 5.75, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
      { Function = BBPlayAnimation, Params = { AnimationName = "spell1_spin_left", ScaleTime = 0, TargetVar = "Owner", Loop = true, Blend = true, Lock = false } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "draven_q_buf.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "L_Hand", TargetBoneName = "weapon_b1", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "AxeLeft", EffectIDVarTable = "CharVars" } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Count", Src2VarTable = "CharVars", Src2Var = "ShownAxes", CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "ShownAxes", Value2 = 2, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DravenSpinningLeft", ResetDuration = 0 } },
      { Function = BBPlayAnimation, Params = { AnimationName = "spell1_spin_left_stop", ScaleTime = 0, TargetVar = "Owner", Loop = true, Blend = true, Lock = false } },
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "AxeLeft", EffectIDVarTable = "CharVars" } },
    } },
    { Function = BBIf, Params = { Src1Var = "Count", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DravenSpinning", ResetDuration = 0 } },
      { Function = BBStopCurrentOverrideAnimation, Params = { AnimationName = "spell1_spin_right", TargetVar = "Owner", Blend = true } },
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "AxeRight", EffectIDVarTable = "CharVars" } },
      { Function = BBSetSpell, Params = { SlotNumber = 2, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DravenAttackP_R", TargetVar = "Owner" } },
      { Function = BBSetSpell, Params = { SlotNumber = 4, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DravenAttackP_RC", TargetVar = "Owner" } },
      { Function = BBOverrideAutoAttack, Params = { OwnerVar = "Owner", SlotType = ExtraSlots, SpellSlot = 2, CriticalSpellSlot = 4, CancelAttack = false, AutoAttackSpellLevel = 1 } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Count", Src2VarTable = "CharVars", Src2Var = "ShownAxes", CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Count", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Run", OwnerVar = "Owner" } },
      { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Idle1", OwnerVar = "Owner" } },
    } },
    { Function = BBIf, Params = { Src1Var = "Count", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "run_Rarm_out", OwnerVar = "Owner" } },
      { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Idle1", OverrideAnim = "idle1_Rarm_out", OwnerVar = "Owner" } },
      { Function = BBSetSpell, Params = { SlotNumber = 2, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DravenSpinningAttack", TargetVar = "Owner" } },
      { Function = BBSetSpell, Params = { SlotNumber = 4, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DravenSpinningAttackCrit", TargetVar = "Owner" } },
      { Function = BBOverrideAutoAttack, Params = { OwnerVar = "Owner", SlotType = ExtraSlots, SpellSlot = 2, CriticalSpellSlot = 4, CancelAttack = false, AutoAttackSpellLevel = 1 } },
    } },
    { Function = BBIf, Params = { Src1Var = "Count", Value2 = 2, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "run_BothArms", OwnerVar = "Owner" } },
      { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Idle1", OverrideAnim = "idle1_BothArms", OwnerVar = "Owner" } },
      { Function = BBSetSpell, Params = { SlotNumber = 2, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DravenSpinningAttack2", TargetVar = "Owner" } },
      { Function = BBSetSpell, Params = { SlotNumber = 4, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DravenSpinningAttack2Crit", TargetVar = "Owner" } },
      { Function = BBOverrideAutoAttack, Params = { OwnerVar = "Owner", SlotType = ExtraSlots, SpellSlot = 2, CriticalSpellSlot = 4, CancelAttack = false, AutoAttackSpellLevel = 1 } },
    } },
    { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "ShownAxes", SrcVar = "Count" } },
  } },
}
