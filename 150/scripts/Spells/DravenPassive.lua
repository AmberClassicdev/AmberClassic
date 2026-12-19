-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Wicked Blades: the passive icon. The bleed is CharScriptDraven's (DravenDot).

-- It also draws the Spinning Axes in hand, from the number of DravenSpinningAttack stacks: the first axe spins in the right hand
-- (spell1_spin_right), a second in the left (spell1_spin_left, ended by spell1_spin_left_stop), each with draven_q_buf.troy on the hand,
-- and Draven runs and stands with one arm or both arms out (run_Rarm_out, idle1_Rarm_out, run_BothArms, idle1_BothArms). All these clips
-- are in the 150 Draven_Base.blnd; when each is played follows the RiotZed 4.17 kit's captured traffic (the 150 server's own calls are
-- not in the client). While an axe is in hand the attack is DravenSpinningAttack (ExtraSpell3, missile Draven_Q_mis.troy).
OnBuffActivateBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "ShownAxes", SrcValue = 0 } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetBuffCountFromCaster, Params = { DestVar = "Count", TargetVar = "Owner", CasterVar = "Owner", BuffName = "DravenSpinningAttack" } },
  { Function = BBIf, Params = { Src1Var = "Count", Src2VarTable = "CharVars", Src2Var = "ShownAxes", CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "ShownAxes", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBPlayAnimation, Params = { AnimationName = "spell1_spin_right", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = true, Lock = false } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "draven_q_buf.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "R_Hand", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "AxeRight", EffectIDVarTable = "CharVars" } },
      { Function = BBOverrideAutoAttack, Params = { OwnerVar = "Owner", SlotType = ExtraSlots, SpellSlot = 2, CancelAttack = false, AutoAttackSpellLevel = 1 } },
    } },
    { Function = BBIf, Params = { Src1Var = "Count", Value2 = 2, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBPlayAnimation, Params = { AnimationName = "spell1_spin_left", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = true, Lock = false } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "draven_q_buf.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "L_Hand", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "AxeLeft", EffectIDVarTable = "CharVars" } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Count", Src2VarTable = "CharVars", Src2Var = "ShownAxes", CompareOp = CO_LESS_THAN }, SubBlocks = {
    { Function = BBIf, Params = { Src1VarTable = "CharVars", Src1Var = "ShownAxes", Value2 = 2, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBPlayAnimation, Params = { AnimationName = "spell1_spin_left_stop", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = true, Lock = false } },
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "AxeLeft", EffectIDVarTable = "CharVars" } },
    } },
    { Function = BBIf, Params = { Src1Var = "Count", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBStopCurrentOverrideAnimation, Params = { AnimationName = "spell1_spin_right", TargetVar = "Owner", Blend = true } },
      { Function = BBSpellEffectRemove, Params = { EffectIDVar = "AxeRight", EffectIDVarTable = "CharVars" } },
      { Function = BBRemoveOverrideAutoAttack, Params = { OwnerVar = "Owner", CancelAttack = false } },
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
