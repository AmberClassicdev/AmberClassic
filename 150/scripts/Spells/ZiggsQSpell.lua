-- Ziggs, Bouncing Bomb: one flight of the bomb (see ZiggsQ.lua). NOT RETAIL: written for Amberline.
-- ZiggsQSpell, ZiggsQSpell2 and ZiggsQSpell3 (the first, second and third flight) are the same script: CharVars.ZiggsQFlight counts the
-- flight that lands. An enemy within 180 of where it lands makes the bomb explode there; else it
-- bounces on to the next point, and the third flight always explodes.
-- Skin: where the 1.0.0.150 client has a "_pool" effect of the same name, Pool Party Ziggs (skin 3 of the character file) gets it;
-- Mad Scientist Ziggs (skin 1) gets the "_scientist" explosion (ZiggsQExplosion_scientist, preloaded by the 150 stubs).
local Land = {
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "LandPos" } },
  -- Riot's 1.0.0.151 replays (335 landings): the bomb bounced past champions 183 and more away and stopped for those up to 184. 180 is fitted.
  { Function = BBSetVarInTable, Params = { DestVar = "Near", SrcValue = 180 } },
  { Function = BBSetVarInTable, Params = { DestVar = "Hits", SrcValue = 0 } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Attacker", CenterVar = "LandPos", Range = 0, RangeVar = "Near",
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "Hits", Src1Value = 0, Src2Value = 1, DestVar = "Hits", MathOp = MO_ADD } },
  } },
}
local Explode = {
  { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "ZiggsSkin" } },
  { Function = BBIf, Params = { Src1Var = "ZiggsSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "LandPos", EffectName = "ZiggsQExplosion_pool.troy", Flags = 0,
        EffectIDVar = "Particle", TargetObjectVar = "Nothing", TargetPosVar = "LandPos", SpecificUnitOnlyVar = "Nothing",
        SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
        FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElseIf, Params = { Src1Var = "ZiggsSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "LandPos", EffectName = "ZiggsQExplosion_scientist.troy", Flags = 0,
        EffectIDVar = "Particle", TargetObjectVar = "Nothing", TargetPosVar = "LandPos", SpecificUnitOnlyVar = "Nothing",
        SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
        FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "LandPos", EffectName = "ZiggsQExplosion.troy", Flags = 0,
        EffectIDVar = "Particle", TargetObjectVar = "Nothing", TargetPosVar = "LandPos", SpecificUnitOnlyVar = "Nothing",
        SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
        FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "ZiggsQ", Effect = 1 } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "ZiggsQ", DataField = "Coefficient" } },
  -- The blast: 240 in the 1.0.0.151 replays (449 units hit, the furthest at 240; no 1.0.0.151 note names it). The wiki of November 2012 says 150 and
  -- the record's CastRadius is 155: 240 is the project owner's choice (22 December).
  { Function = BBSetVarInTable, Params = { DestVar = "Radius", SrcValue = 240 } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Attacker", CenterVar = "LandPos", Range = 0, RangeVar = "Radius",
      Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
    { Function = BBBreakSpellShields, Params = { TargetVar = "Unit" } },
    { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Unit", Damage = 0,
        DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
        SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "ZiggsSkin" } },
    { Function = BBIf, Params = { Src1Var = "ZiggsSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Unit", EffectName = "ZiggsQ_tar_pool.troy", Flags = 0, EffectIDVar = "Hit",
          TargetObjectVar = "Unit", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
          FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Unit", EffectName = "ZiggsQ_tar.troy", Flags = 0, EffectIDVar = "Hit",
          TargetObjectVar = "Unit", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
          FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true } },
    } },
  } },
}
-- The next flight from here to CharVars.<Next> (ZiggsQSecond, ZiggsQThird), cast from this point (extra slot NextSlot).
local Bounce = {
  { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "ZiggsSkin" } },
  { Function = BBIf, Params = { Src1Var = "ZiggsSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "LandPos", EffectName = "ZiggsQBounce_Pool.troy", Flags = 0,
        EffectIDVar = "Particle", TargetObjectVar = "Nothing", TargetPosVar = "LandPos", SpecificUnitOnlyVar = "Nothing",
        SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
        FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "LandPos", EffectName = "ZiggsQBounce.troy", Flags = 0,
        EffectIDVar = "Particle", TargetObjectVar = "Nothing", TargetPosVar = "LandPos", SpecificUnitOnlyVar = "Nothing",
        SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
        FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
  } },
  { Function = BBSpawnMinion, Params = { Name = "k", Skin = "TestCubeRender10Vision", AiScript = "idle.lua", PosVar = "NextPos",
      Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = false, Invulnerable = true, MagicImmune = true,
      IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "Landing", GoldRedirectTargetVar = "Attacker" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Landing", AttackerVar = "Attacker", BuffName = "ExpirationTimer",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 3,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
  { Function = BBSpellCast, Params = { CasterVar = "Attacker", TargetVar = "Landing", PosVar = "NextPos", EndPosVar = "NextPos",
      OverrideCastPosition = true, OverrideCastPosVar = "LandPos", SlotNumber = 0, SlotNumberVar = "NextSlot", SlotType = ExtraSlots,
      OverrideForceLevel = 0, OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true,
      UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
}
TargetExecuteBuildingBlocks = {
  { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Land },
  { Function = BBIf, Params = { Src1Var = "Hits", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = Explode },
  { Function = BBElseIf, Params = { Src1Var = "ZiggsQFlight", Src1VarTable = "CharVars", Value2 = 3, CompareOp = CO_GREATER_THAN_OR_EQUAL },
    SubBlocks = Explode },
  { Function = BBElseIf, Params = { Src1Var = "ZiggsQFlight", Src1VarTable = "CharVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "ZiggsQFlight", DestVarTable = "CharVars", SrcValue = 2 } },
    { Function = BBSetVarInTable, Params = { DestVar = "NextPos", SrcVar = "ZiggsQSecond", SrcVarTable = "CharVars" } },
    -- ZiggsQSpell2 is Data*ExtraSpell6 of Ziggs: extra slot 5.
    { Function = BBSetVarInTable, Params = { DestVar = "NextSlot", SrcValue = 5 } },
    { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Bounce },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "ZiggsQFlight", DestVarTable = "CharVars", SrcValue = 3 } },
    { Function = BBSetVarInTable, Params = { DestVar = "NextPos", SrcVar = "ZiggsQThird", SrcVarTable = "CharVars" } },
    -- ZiggsQSpell3 is Data*ExtraSpell7: extra slot 6.
    { Function = BBSetVarInTable, Params = { DestVar = "NextSlot", SrcValue = 6 } },
    { Function = BBIf, Params = { Value1 = 1, Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = Bounce },
  } },
}
