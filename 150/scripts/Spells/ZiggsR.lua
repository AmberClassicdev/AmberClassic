-- Ziggs, Mega Inferno Bomb (R), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- The bomb flies to the target point (at a placemarker, as the release's stubs preload) and deals Effect1 + Coefficient * AP magic damage
-- within the spell's CastRadius, Effect2 % of that further out (80 % since V1.0.0.147b).
-- As Riot's server sent it (151 spectator replays 079770ba, 1c144f95, 87004ffe, 23 casts seen from the other team; the 1.0.0.151 notes
-- change only Ziggs's passive):
-- * the bomb is one of four spells of the client, named into extra slot 0 at the launch (ChangeSlotSpellData "ziggsRBoom",
--   "ziggsRBoomMedium", "ziggsRBoomLong", 23 of 23): ZiggsRBoom flies 1.2 s whatever the distance (MissileFixedTravelTime), the others at
--   1550 units/s with a flatter arc each (MissileGravity 25, 13, 6.5). Seen: ZiggsRBoom from 44 to 1563 units, Medium at 2489 and 2556,
--   Long at 3746; ExtraLong was not thrown. CHOICE, no source for the limits: 1860 (where 1550 units/s takes the same 1.2 s), 3000, 4200.
-- * a short throw (ZiggsRBoom) lights the landing zone at the launch (ZiggsR_flames_green_team / _red_team) and the other team gets no
--   ZiggsR_green_preindicator; a longer throw shows ZiggsR_green_preindicator to the other team too at the launch and lights the zone
--   later, 1.39 to 1.45 s before the blast.
-- * the hidden buff ZiggsRImpactSound (type 2, 1.0 s, caster Ziggs) goes on a unit at the target: 0.04 to 0.24 s after the launch of a
--   short throw, with the flames of a longer one. Both late moments fit "flight - 1.5 s, at the server's next quarter-second pass";
--   here the wait is flight - 1.5 s plus half a pass (0.125 s), on the landing placemarker (buff ZiggsRWarning, ours, never sent).
-- Deduction: Ziggs's own team is not in those replays. That it gets no preindicator on a short throw either follows the other team's view.
-- Skin: where the 1.0.0.150 client has a "_pool" effect of the same name, Pool Party Ziggs (skin 3 of the character file) gets it.
local Flames = {
  { Function = BBIf, Params = { Src1Var = "ZiggsSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "TargetPos", EffectName = "ZiggsR_flames_green_team_pool.troy",
        EffectNameForOtherTeam = "ZiggsR_flames_red_team_pool.troy", Flags = 0, EffectIDVar = "Flames1", EffectID2Var = "Flames2",
        TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false,
        FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "TargetPos", EffectName = "ZiggsR_flames_green_team.troy",
        EffectNameForOtherTeam = "ZiggsR_flames_red_team.troy", Flags = 0, EffectIDVar = "Flames1", EffectID2Var = "Flames2",
        TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
        FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false,
        FollowsGroundTilt = false, FacesTarget = false } },
  } },
}
SelfExecuteBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "OwnerPos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos" } },
  { Function = BBDistanceBetweenPoints, Params = { DestVar = "Distance", Point1Var = "OwnerPos", Point2Var = "TargetPos" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Range", DataField = "CastRange" } },
  { Function = BBIf, Params = { Src1Var = "Distance", Src2Var = "Range", CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 0, DistanceVar = "Range", OffsetAngle = 0,
        PositionVar = "TargetPos" } },
  } },
  { Function = BBSpawnMinion, Params = { Name = "k", Skin = "TestCubeRender10Vision", AiScript = "idle.lua", PosVar = "TargetPos",
      Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = false, Invulnerable = true, MagicImmune = true,
      IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "Landing", GoldRedirectTargetVar = "Attacker" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Landing", AttackerVar = "Attacker", BuffName = "ExpirationTimer",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 8,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  -- Ziggs's team sees where the bomb falls: "Diameter of Sight 700" on the wiki's Ziggs page as of 13 November 2012. Reconstruction: how
  -- long (8 s here, the longest flight and the blast).
  { Function = BBAddPosPerceptionBubble, Params = { TeamVar = "TeamID", Radius = 350, PosVar = "TargetPos", Duration = 8,
      SpecificUnitsClientOnlyVar = "Nothing", RevealSteath = false, BubbleIDVar = "Bubble" } },
  { Function = BBIf, Params = { Src1Var = "Distance", Src2Var = "Range", CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Distance", SrcVar = "Range" } },
  } },
  { Function = BBMath, Params = { Src1Var = "Distance", Src1Value = 0, Src2Value = 1550, DestVar = "Flight", MathOp = MO_DIVIDE } },
  { Function = BBSetVarInTable, Params = { DestVar = "Late", DestVarTable = "NextBuffVars", SrcValue = 1 } },
  { Function = BBIf, Params = { Src1Var = "Distance", Value2 = 1860, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSetSpell, Params = { SlotNumber = 0, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "ziggsRBoom", TargetVar = "Owner" } },
    { Function = BBSetVarInTable, Params = { DestVar = "Flight", SrcValue = 1.2 } },
    { Function = BBSetVarInTable, Params = { DestVar = "Late", DestVarTable = "NextBuffVars", SrcValue = 0 } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Distance", Value2 = 3000, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSetSpell, Params = { SlotNumber = 0, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "ziggsRBoomMedium", TargetVar = "Owner" } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "Distance", Value2 = 4200, CompareOp = CO_LESS_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSetSpell, Params = { SlotNumber = 0, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "ziggsRBoomLong", TargetVar = "Owner" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSetSpell, Params = { SlotNumber = 0, SlotType = ExtraSlots, SlotBook = SPELLBOOK_CHAMPION, SpellName = "ziggsRBoomExtraLong", TargetVar = "Owner" } },
  } },
  { Function = BBMath, Params = { Src1Var = "Flight", Src1Value = 0, Src2Value = 1.5, DestVar = "Wait", MathOp = MO_SUBTRACT } },
  { Function = BBMath, Params = { Src1Var = "Wait", Src1Value = 0, Src2Value = 0, DestVar = "Wait", MathOp = MO_MAX } },
  { Function = BBMath, Params = { Src1Var = "Wait", Src1Value = 0, Src2Value = 0.125, DestVar = "Wait", MathOp = MO_ADD } },
  { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "ZiggsSkin" } },
  { Function = BBIf, Params = { Src1Var = "Late", Src1VarTable = "NextBuffVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "ZiggsSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "TargetPos", EffectName = "ZiggsR_green_preindicator_pool.troy",
          Flags = 0, EffectIDVar = "Mark", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN,
          UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
          FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "TargetPos", EffectName = "ZiggsR_green_preindicator.troy",
          Flags = 0, EffectIDVar = "Mark", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN,
          UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
          FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
    } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = Flames },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Landing", AttackerVar = "Attacker", BuffName = "ZiggsRWarning",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0,
      DurationVar = "Wait", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
  -- ZiggsRBoom is Data*ExtraSpell1 of Ziggs: extra slot 0, renamed above.
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Landing", PosVar = "TargetPos", EndPosVar = "TargetPos",
      OverrideCastPosition = false, SlotNumber = 0, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
      OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
      UpdateAutoAttackTimer = false } },
}
