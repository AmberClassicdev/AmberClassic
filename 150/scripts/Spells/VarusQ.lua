-- Varus, Piercing Arrow (Q), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- A charged shot: holding the key readies it, letting go fires (the 1.0.0.150 client; its tooltip calls the release the second cast).
-- The cast starts the charge (the VarusQ buff, named after the release's stub: one file is the spell and its buff) and Varus moves
-- 20 % slower while he holds it. The client sends charge updates with its aim and, when the key is let go, a release flag (the server's
-- ChargePackets: CharVars ChargePosition and ChargeReleased; CharVars.Charging tells the server a charge runs). At the release the arrow
-- (VarusQMissile, extra slot 0) flies toward the aim. Charge = time held / the data's ChannelDuration, at most 1. The range grows from
-- the data's CastRange to its CastRangeGrowthMax over its CastRangeGrowthDuration (the figures the 1.0.0.150 client draws its growing
-- aim line with: 925 to 1600 in 1.3 s); the damage goes from Effect1 to Effect2, and the total attack damage ratio from
-- Coefficient (100 %) to 160 %. Each enemy after the first takes Effect3 % less, down to 33 % (VarusQMissile). Held too long
-- without a release, the shot fails and Effect4 % of the mana cost comes back. The tooltip says 4 s (Effect5); Riot's servers announced VarusQ
-- for 5 s (435 of 435 in the 1.0.0.151 and 152 replays), let shots go 4.25, 4.35 and 4.49 s after the charge effect and failed the two that were
-- never let go 4.66 s after it.
-- Sources: the 1.0.0.150 tooltip (20 % slow, 4 s, half the mana back, minimum 33 %); a guide of September 2012 quoting the tooltip
-- (+1.0 to +1.6 per attack damage; the wiki's patch history has 165 % later). Reconstruction: the linear growth.
-- What the client shows, all named by the 1.0.0.150 stub and the model's clips: VarusQChannel and VarusQChannel2 while he holds the
-- shot, the clips Spell1_Idle and Spell1_Walk in place of his idle and run, Spell1_Fire at the release (the data's
-- AnimationWinddownName), VarusQExpire when the shot fails. As Riot's 4.14-4.16 servers sent them (RiotZed kit.varus.traffic-416): the charge
-- buff hidden from the client, VarusQChannel on BUFFBONE_GLB_CHANNEL_LOC aimed at the bow hand's r_finger_b, VarusQChannel2 on root.

SelfExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
        OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  -- CharVars.ChargeReleased is cleared by the server when the key is pressed (SpellSystem.NoteChargePress), not here: a key let go
  -- within the cast's windup has already sent its release, and the charge then fires on its first update.
  { Function = BBSetVarInTable, Params = { DestVar = "Charging", DestVarTable = "CharVars", SrcValue = 1 } },
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  { Function = BBSetVarInTable, Params = { DestVar = "ChargePosition", DestVarTable = "CharVars", SrcVar = "TargetPos" } },
  { Function = BBGetGameTime, Params = { SecondsVar = "Start" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Start", DestVarTable = "NextBuffVars", SrcVar = "Start" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", DestVarTable = "NextBuffVars", SrcVar = "Level" } },
  -- Riot's 1.0.0.151 servers (Varus unchanged by 151's notes; 163 casts in 73 replays): the clip Spell1 at the cast, VarusQ (hidden),
  -- VarusQLaunch (shown, 4 s, taken off at the release) and VarusQLaunchSound (hidden, 4 s, left to run out).
  { Function = BBPlayAnimation, Params = { AnimationName = "Spell1", TargetVar = "Owner", ScaleTime = 0, Loop = false, Blend = false, Lock = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "VarusQLaunch", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 4, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "VarusQLaunchSound", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 4, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = true } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "VarusQ", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 5, BuffVarsTable = "NextBuffVars", TickRate = 0.05,
      CanMitigateDuration = false, IsHiddenOnClient = true } },
}
OnBuffActivateBuildingBlocks = {
  -- He does not attack while he holds the shot: Riot's servers cleared the CanAttack bit of his action state for the length of the charge and gave it
  -- back at the release (390 of the 408 charges read in the 1.0.0.151 and 152 replays), and sent none of his 4467 attacks inside one. The 1.0.0.150 client
  -- needs it: an attack replaces the cast it watches while the bow is drawn (0x837e20, 0x833310), and it then drops the charge without sending the release.
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanAttack } },
  { Function = BBRequireVar, Params = { RequiredVar = "Start", RequiredVarTable = "InstanceVars" } },
  { Function = BBRequireVar, Params = { RequiredVar = "Level", RequiredVarTable = "InstanceVars" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "BUFFBONE_GLB_CHANNEL_LOC", TargetBoneName = "r_finger_b", EffectName = "VarusQChannel.troy", Flags = 0, EffectIDVar = "Channel", EffectIDVarTable = "InstanceVars",
      TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "root", EffectName = "VarusQChannel2.troy", Flags = 0, EffectIDVar = "Channel2", EffectIDVarTable = "InstanceVars",
      TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
        FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  -- Riot's servers also replaced Idle2 to Idle4 (163 of 163 charges in the 1.0.0.151 replays): left out, his .blnd has none of them and the
  -- client only ever asks for Idle1.
  { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Run", OverrideAnim = "Spell1_Walk", OwnerVar = "Owner" } },
  { Function = BBOverrideAnimation, Params = { ToOverrideAnim = "Idle1", OverrideAnim = "Spell1_Idle", OwnerVar = "Owner" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanAttack } },
  -- Multiplicative: Varus already slowed keeps 0.93 of his speed (1 - 0.35 x 0.2) in Riot's replays (13 charges, 1.0.0.146 to 152), 0.8 otherwise.
  { Function = BBIncStat, Params = { Stat = IncPercentMultiplicativeMovementSpeedMod, TargetVar = "Owner", Delta = -0.2 } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "ChargeReleased", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
  } },
  -- A control that takes his casts away ends the charge at once, like a hold that runs out: Riot's servers did so at a silence, a taunt and a stun
  -- (every one seen inside a charge in the 1.0.0.151 and 152 replays), with VarusQExpire and half the mana back; a slow left it running.
  { Function = BBGetStatus, Params = { TargetVar = "Owner", DestVar = "CanCast", Status = GetCanCast } },
  { Function = BBGetStatus, Params = { TargetVar = "Owner", DestVar = "Taunted", Status = GetTaunted } },
  { Function = BBIf, Params = { Src1Var = "CanCast", Value2 = false, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
  } },
  { Function = BBIf, Params = { Src1Var = "Taunted", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
  } },
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Var = "Start", Src2VarTable = "InstanceVars", Src2Value = 0, DestVar = "Held", MathOp = MO_SUBTRACT } },
  { Function = BBIf, Params = { Src1Var = "Held", Value2 = 4.63, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCanAttack } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Channel", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellBuffRemove, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "VarusQLaunch" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Channel2", EffectIDVarTable = "InstanceVars" } },
  { Function = BBClearOverrideAnimation, Params = { ToOverrideAnim = "Idle1", OwnerVar = "Owner" } },
  -- The run is VarusRunSpeed's again: its next pass names the clip of his speed.
  { Function = BBSetVarInTable, Params = { DestVar = "RunAnim", DestVarTable = "CharVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "Released", SrcVar = "ChargeReleased", SrcVarTable = "CharVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "ChargeReleased", DestVarTable = "CharVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "Charging", DestVarTable = "CharVars", SrcValue = 0 } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", SrcVar = "Level", SrcVarTable = "InstanceVars" } },
  { Function = BBIf, Params = { Src1Var = "Released", Value2 = 1, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
      { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "VarusQExpire.troy", Flags = 0, EffectIDVar = "Fx",
          TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
            FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Cost", SpellName = "VarusQ", DataField = "ManaCost", DataFieldByLevel = true, LevelVar = "Level" } },
      { Function = BBGetSpellEffect, Params = { DestVar = "Refund", SpellName = "VarusQ", Effect = 4, LevelVar = "Level" } },
      { Function = BBMath, Params = { Src1Var = "Cost", Src1Value = 0, Src2Var = "Refund", Src2Value = 0, DestVar = "Refund", MathOp = MO_MULTIPLY } },
      { Function = BBMath, Params = { Src1Var = "Refund", Src1Value = 0, Src2Value = 0.01, DestVar = "Refund", MathOp = MO_MULTIPLY } },
      { Function = BBIncPAR, Params = { TargetVar = "Owner", Delta = 0, DeltaVar = "Refund", PARType = PAR_MANA } },
      -- Riot's servers stopped the cast here (InstantStopAttack, in the frame the charge failed): the client lets go of the bow on it.
      { Function = BBEndChargeCast150, Params = { OwnerVar = "Owner", SlotNumber = 0, Failed = true } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Released", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
    { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Var = "Start", Src2VarTable = "InstanceVars", Src2Value = 0, DestVar = "Held",
        MathOp = MO_SUBTRACT } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Full", SpellName = "VarusQ", DataField = "ChannelDuration" } },
    { Function = BBMath, Params = { Src1Var = "Held", Src1Value = 0, Src2Var = "Full", Src2Value = 0, DestVar = "Charge", MathOp = MO_DIVIDE } },
    { Function = BBMath, Params = { Src1Var = "Charge", Src1Value = 0, Src2Value = 1, DestVar = "Charge", MathOp = MO_MIN } },
    { Function = BBMath, Params = { Src1Var = "Charge", Src1Value = 0, Src2Value = 0, DestVar = "Charge", MathOp = MO_MAX } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Range", SpellName = "VarusQ", DataField = "CastRange" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "FarRange", SpellName = "VarusQ", DataField = "CastRangeGrowthMax" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "GrowTime", SpellName = "VarusQ", DataField = "CastRangeGrowthDuration" } },
    { Function = BBMath, Params = { Src1Var = "Held", Src1Value = 0, Src2Var = "GrowTime", Src2Value = 0, DestVar = "Reach", MathOp = MO_DIVIDE } },
    { Function = BBMath, Params = { Src1Var = "Reach", Src1Value = 0, Src2Value = 1, DestVar = "Reach", MathOp = MO_MIN } },
    { Function = BBMath, Params = { Src1Var = "Reach", Src1Value = 0, Src2Value = 0, DestVar = "Reach", MathOp = MO_MAX } },
    { Function = BBMath, Params = { Src1Var = "FarRange", Src1Value = 0, Src2Var = "Range", Src2Value = 0, DestVar = "Extra", MathOp = MO_SUBTRACT } },
    { Function = BBMath, Params = { Src1Var = "Extra", Src1Value = 0, Src2Var = "Reach", Src2Value = 0, DestVar = "Extra", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "Range", Src1Value = 0, Src2Var = "Extra", Src2Value = 0, DestVar = "Range", MathOp = MO_ADD } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Low", SpellName = "VarusQ", Effect = 1, LevelVar = "Level" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "High", SpellName = "VarusQ", Effect = 2, LevelVar = "Level" } },
    { Function = BBMath, Params = { Src1Var = "High", Src1Value = 0, Src2Var = "Low", Src2Value = 0, DestVar = "Gap", MathOp = MO_SUBTRACT } },
    { Function = BBMath, Params = { Src1Var = "Gap", Src1Value = 0, Src2Var = "Charge", Src2Value = 0, DestVar = "Gap", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "Low", Src1Value = 0, Src2Var = "Gap", Src2Value = 0, DestVar = "Damage", MathOp = MO_ADD } },
    { Function = BBGetTotalAttackDamage, Params = { TargetVar = "Owner", DestVar = "TotalAD" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "VarusQ", DataField = "Coefficient" } },
    { Function = BBMath, Params = { Src1Var = "Charge", Src1Value = 0, Src2Value = 0.65, DestVar = "Growth", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "Growth", Src1Value = 0, Src2Value = 1, DestVar = "Growth", MathOp = MO_ADD } },
    { Function = BBMath, Params = { Src1Var = "Ratio", Src1Value = 0, Src2Var = "Growth", Src2Value = 0, DestVar = "Ratio", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "TotalAD", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, DestVar = "ADPart", MathOp = MO_MULTIPLY } },
    { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Var = "ADPart", Src2Value = 0, DestVar = "QDamage", DestVarTable = "CharVars",
        MathOp = MO_ADD } },
    { Function = BBSetVarInTable, Params = { DestVar = "QHits", DestVarTable = "CharVars", SrcValue = 0 } },
    { Function = BBSetVarInTable, Params = { DestVar = "Aim", SrcVar = "ChargePosition", SrcVarTable = "CharVars" } },
    { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "Aim" } },
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell1_Fire", TargetVar = "Owner", ScaleTime = 0, Loop = false, Blend = false, Lock = false } },
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Range", OffsetAngle = 0, PositionVar = "EndPos" } },
    { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Nothing", PosVar = "EndPos", EndPosVar = "EndPos",
        OverrideCastPosition = false, SlotNumber = 0, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
        OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
        UpdateAutoAttackTimer = false } },
    -- Riot's 1.0.0.151 servers then sent VarusQ's cast answer again, aimed at the release and flagged as the end of the charge: the client
    -- lets go of the bow and closes the cast bar only on it (without it the bow stayed drawn after the shot: owner report, 20 December 2026).
    { Function = BBEndChargeCast150, Params = { OwnerVar = "Owner", SlotNumber = 0, AimVar = "Aim" } },
  } },
}
