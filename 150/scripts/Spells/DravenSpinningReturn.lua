-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- The Spinning Axe flying back from the target to its landing point, the hidden cube it is thrown at. It comes down 1.2 s after the hit
-- (MissileFixedTravelTime) and is caught at that instant or lost: in Riot's traffic (1.0.0.151 replays, Draven unchanged in 151) 545 of 546
-- catches come 1.1 to 1.3 s after the axe's reticle, none later. The reach is this record's CastRadius (100, read at run time) plus Draven's
-- own radius (PathfindingCollisionRadius, 44.2), as an area scan counts it: he stood up to 145 from the point in those catches (one in ten
-- beyond 113). A catch puts an axe back in hand (DravenSpinningAttack, renewed when he holds two) and resets Blood Rush's cooldown (the
-- release notes: "Catching a Spinning Axe refreshes its cooldown"). It plays spell1_Rarm_catch, a clip of the 150 Draven_Base.blnd, or
-- spell1_Larm_catch when an axe is already in hand (it goes to the left hand); both unblended (flags 0x80) in Riot's traffic, 438 right and
-- 48 left catches, DravenSpinning re-added with the axe.
TargetExecuteBuildingBlocks = {
  { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "LandPos" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "CatchRadius", Effect = 0, DataField = "CastRadius", SpellName = "DravenSpinningReturn" } },
  { Function = BBMath, Params = { Src1Var = "CatchRadius", Src1Value = 0, Src2Value = 44.2, MathOp = MO_ADD, DestVar = "CatchRadius" } },
  { Function = BBDistanceBetweenObjectAndPoint, Params = { ObjectVar = "Owner", PointVar = "LandPos", DestVar = "Distance" } },
  { Function = BBIf, Params = { Src1Var = "Distance", Src2Var = "CatchRadius", CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
      { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
      -- Soul Reaper Draven (skin 1): the 150 client ships Draven_Q_ReticleCatchSuccess_reaper; no replay shows the skin, the variant is a choice.
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "DravenSkin" } },
      { Function = BBIf, Params = { Src1Var = "DravenSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "draven_q_reticlecatchsuccess_reaper.troy", BindObjectVar = "Nothing", PosVar = "LandPos", TargetObjectVar = "Nothing", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "draven_q_reticlecatchsuccess.troy", BindObjectVar = "Nothing", PosVar = "LandPos", TargetObjectVar = "Nothing", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
      } },
      { Function = BBSpellEffectCreate, Params = { EffectName = "draven_qcatch_indicator.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "R_Hand", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
      { Function = BBGetBuffCountFromCaster, Params = { DestVar = "Held", TargetVar = "Owner", CasterVar = "Owner", BuffName = "DravenSpinningAttack" } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DravenSpinning", IsHiddenOnClient = true, BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_CombatEnchancer, Duration = 5.75, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DravenSpinningAttack", BuffAddType = BUFF_STACKS_AND_RENEWS, BuffType = BUFF_CombatEnchancer, Duration = 5.75, MaxStack = 2, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
      { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SlotNumber = 1, Src = 0, BroadcastEvent = false } },
      { Function = BBIf, Params = { Src1Var = "Held", Value2 = 1, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBPlayAnimation, Params = { AnimationName = "spell1_Larm_catch", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBPlayAnimation, Params = { AnimationName = "spell1_Rarm_catch", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
      } },
    } },
  } },
}
