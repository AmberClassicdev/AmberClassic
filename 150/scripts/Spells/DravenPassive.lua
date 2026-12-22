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
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "ShownAxes", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RecallSounds", SrcValue = 0 } },
}
-- How his attacks leave, as in Riot's traffic (1.0.0.151 replays, four games, 1 511 plain attacks and 650 with an axe; Draven unchanged in 151):
-- * Without an axe the attack is his plain one (BasicAttack packet, slot 0x40 right hand, 0x41 left hand, 0x44 critical). As it leaves,
--   ExtraSpell6 is named after the throw and that spell flies to the target: DravenAttackP_R for slot 0x40 (549 of 549), DravenAttackP_L for 0x41
--   (585 of 585), DravenAttackP_RC for 0x44; the 150 stubs of DravenBasicAttack, DravenBasicAttack2 and DravenCritAttack preload the same three.
-- * With an axe the attack is cast as DravenSpinningAttack / ...Crit (two axes: DravenSpinningAttack2 / ...2Crit): the pair is named into
--   ExtraSpell3 and ExtraSpell5 and set as his attack just before each cast, and unset as it leaves. Which hand throws first with two is
--   the RiotZed 4.17 kit's reading (no 2012 source).
-- * A plain attack that finds an axe in hand when it leaves (one caught during its windup) throws it: DravenAttackP_RQ from any slot (73).
-- * The axe is spent as the attack leaves (0.07 to 0.23 s after the cast, its hit up to 0.55 s later), not at the hit.
-- * On a turret the attack stays the plain one and keeps the axe (80 attacks of 80).
-- What a missed attack does with an axe was not seen: it keeps it here.
BuffOnPreAttackBuildingBlocks = {
  { Function = BBGetBuffCountFromCaster, Params = { DestVar = "Axes", TargetVar = "Owner", CasterVar = "Owner", BuffName = "DravenSpinningAttack" } },
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_AI }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Axes", SrcValue = 0 } },
  } },
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_TURRET }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Axes", SrcValue = 0 } },
  } },
  { Function = BBIf, Params = { Src1Var = "Axes", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBRemoveOverrideAutoAttack, Params = { OwnerVar = "Owner", CancelAttack = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Axes", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSetSpell, Params = { SlotNumber = 2, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DravenSpinningAttack", TargetVar = "Owner" } },
      { Function = BBSetSpell, Params = { SlotNumber = 4, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DravenSpinningAttackCrit", TargetVar = "Owner" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSetSpell, Params = { SlotNumber = 2, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DravenSpinningAttack2", TargetVar = "Owner" } },
      { Function = BBSetSpell, Params = { SlotNumber = 4, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DravenSpinningAttack2Crit", TargetVar = "Owner" } },
    } },
    { Function = BBOverrideAutoAttack, Params = { OwnerVar = "Owner", SlotType = ExtraSlots, SpellSlot = 2, CriticalSpellSlot = 4, CancelAttack = false, AutoAttackSpellLevel = 1 } },
  } },
}
-- AttackSlot (NOT RETAIL, set by the server): the slot of the attack that leaves, 0 to 3 normal, 4 critical, 5 and 6 miss and dodge, -1 when it
-- was cast with an axe. The right-hand axe leaves with Spell1_RWpn_off, looped and unblended (flags 0x81): one axe in hand, never with
-- the left-hand pair; the catch clip is the next one (411 of 593), else the next spin.
BuffOnLaunchAttackBuildingBlocks = {
  { Function = BBGetBuffCountFromCaster, Params = { DestVar = "Axes", TargetVar = "Owner", CasterVar = "Owner", BuffName = "DravenSpinningAttack" } },
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_AI }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Axes", SrcValue = 0 } },
  } },
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_TURRET }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Axes", SrcValue = 0 } },
  } },
  { Function = BBIf, Params = { Src1Var = "AttackSlot", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Axes", SrcValue = 0 } },
  } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "AxeThrown", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "AxeCaughtInSwing", SrcValue = false } },
  { Function = BBIf, Params = { Src1Var = "AttackSlot", Value2 = 0, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Axes", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
      { Function = BBSetSpell, Params = { SlotNumber = 5, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DravenAttackP_RQ", TargetVar = "Owner" } },
      { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "AxeCaughtInSwing", SrcValue = true } },
    } },
    { Function = BBElseIf, Params = { Src1Var = "AttackSlot", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSetSpell, Params = { SlotNumber = 5, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DravenAttackP_RC", TargetVar = "Owner" } },
    } },
    { Function = BBElseIf, Params = { Src1Var = "AttackSlot", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSetSpell, Params = { SlotNumber = 5, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DravenAttackP_L", TargetVar = "Owner" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSetSpell, Params = { SlotNumber = 5, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "DravenAttackP_R", TargetVar = "Owner" } },
    } },
    { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Target", PosVar = "Target", EndPosVar = "Target", SlotType = ExtraSlots, SlotNumber = 5, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
  } },
  { Function = BBIf, Params = { Src1Var = "Axes", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Axes", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBPlayAnimation, Params = { AnimationName = "Spell1_RWpn_off", ScaleTime = 0, TargetVar = "Owner", Loop = true, Blend = false, Lock = false } },
    } },
    { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "AxeThrown", SrcValue = 1 } },
    { Function = BBSpellBuffRemoveStacks, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DravenSpinningAttack", NumStacks = 1 } },
  } },
  { Function = BBRemoveOverrideAutoAttack, Params = { OwnerVar = "Owner", CancelAttack = false } },
}
-- The recall's sound: the 150 DravenPassive preloads draven_recall_sound.troy and its Soul Reaper variant. In the 1.0.0.151 replays (Draven
-- unchanged in 151, 29 recalls) it starts 0.01 to 0.26 s after the Recall buff and is taken down 0.01 to 0.26 s after that buff ends, recall
-- finished or not: this buff's update looks for Recall. The _reaper variant for skin 1 is a choice (no replay of the skin).
-- The axes in hand are drawn at once (replays: spell1_spin_right and draven_q_buf.troy in the packet of the Spinning Axe cast answer, 183 of 183):
-- the buff updates every step (TickRate 0.03 in CharScriptDraven); its tooltip and the recall's sound keep the 0.25 s of an ordinary buff.
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TrackTimeVarTable = "InstanceVars", TrackTimeVar = "SlowUpdate", ExecuteImmediately = true, TimeBetweenExecutions = 0.25 }, SubBlocks = {
    -- Wicked Blades' tooltip (Riot's replays, Draven's buff slot 2): @f1@ = 30 + 4 x level, the bleed's total (CharScriptDraven), @f2@ = its 4 seconds.
    { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "TipLevel" } },
    { Function = BBMath, Params = { Src1Var = "TipLevel", Src1Value = 0, Src2Value = 4, MathOp = MO_MULTIPLY, DestVar = "TipBleed" } },
    { Function = BBMath, Params = { Src1Var = "TipBleed", Src1Value = 0, Src2Value = 30, MathOp = MO_ADD, DestVar = "TipBleed" } },
    { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "TipBleed", Index = 1 } },
    { Function = BBSetBuffToolTipVar, Params = { Value = 4, Index = 2 } },
    { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Nothing", BuffName = "Recall" }, SubBlocks = {
      { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "RecallSounds", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RecallSounds", SrcValue = 1 } },
        { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "DravenSkin" } },
        { Function = BBIf, Params = { Src1Var = "DravenSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "draven_recall_sound_reaper.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "RecallSound", EffectIDVarTable = "CharVars" } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "draven_recall_sound.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "RecallSound", EffectIDVarTable = "CharVars" } },
        } },
      } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "RecallSounds", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "RecallSounds", SrcValue = 0 } },
        { Function = BBSpellEffectRemove, Params = { EffectIDVar = "RecallSound", EffectIDVarTable = "CharVars" } },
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
    } },
    { Function = BBIf, Params = { Src1Var = "Count", Value2 = 2, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "run_BothArms", OwnerVar = "Owner" } },
      { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Idle1", OverrideAnim = "idle1_BothArms", OwnerVar = "Owner" } },
    } },
    { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "ShownAxes", SrcVar = "Count" } },
  } },
}
