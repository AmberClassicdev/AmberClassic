-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Draven: the passive buff (DravenPassive), Wicked Blades on critical strikes (DravenDot) and the Spinning Axe on attack hits
-- (one axe spent per attack, as it leaves: Spells/DravenPassive.lua).
-- Soul Reaver Draven (skin 1) has his own impacts: the 150 client preloads draven_basicattack_tar_shadow, draven_crit_tar_shadow and draven_q_tar_shadow in the stubs of DravenAttackP_* and
-- DravenSpinningAttack* beside the base ones and ships the files, drawn
-- with the skin's own textures.
CharOnActivateBuildingBlocks = {
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ChampionChampionDelta", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "APBonusDamageToTowers", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Internal, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DravenPassive", BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Aura, Duration = 25000, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0.03 } },
  -- Riot's replays: his axes' idle loop, once, at the start.
  { Function = BBPlayAnimation, Params = { AnimationName = "Idle_backup", ScaleTime = 0, TargetVar = "Owner", Loop = true, Blend = true, Lock = false } },
}
CharOnHitUnitBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Critical, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_AI }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
        { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "OwnerLevel" } },
        { Function = BBMath, Params = { Src1Var = "OwnerLevel", Src1Value = 0, Src2Value = 4, MathOp = MO_MULTIPLY, DestVar = "DotTotal" } },
        { Function = BBMath, Params = { Src1Var = "DotTotal", Src1Value = 0, Src2Value = 30, MathOp = MO_ADD, DestVar = "DotTotal" } },
        { Function = BBMath, Params = { Src1Var = "DotTotal", Src1Value = 0, Src2Value = 4, MathOp = MO_DIVIDE, DestVarTable = "NextBuffVars", DestVar = "TickDamage" } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "DravenDot", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatDehancer, Duration = 4, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "draven_passive_tar.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
      } },
    } },
  } },
  -- Whether this attack left with an axe (DravenPassive's BuffOnLaunchAttack, which spent it).
  { Function = BBSetVarInTable, Params = { DestVar = "Axes", SrcVarTable = "CharVars", SrcVar = "AxeThrown", SrcValue = 0 } },
  -- An attack without an axe: Draven_BasicAttack_tar.troy at the chest of whatever it hits, turrets included, or Draven_crit_tar.troy on a
  -- critical strike (1.0.0.151 replays, Draven unchanged in 151: 1136 and 118; the attack records name no hit effect).
  -- Soul Reaver's own Draven_BasicAttack_tar_shadow.troy has no bone (405 of 405 in the replays of 1.0.0.148 and 151).
  { Function = BBIf, Params = { Src1Var = "Axes", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Critical, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "DravenSkin" } },
      { Function = BBIf, Params = { Src1Var = "DravenSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Draven_crit_tar_shadow.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Draven_crit_tar.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
      } },
    } },
    { Function = BBElseIf, Params = { Src1Var = "HitResult", Value2 = HIT_Miss, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "DravenSkin" } },
      { Function = BBIf, Params = { Src1Var = "DravenSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Draven_BasicAttack_tar_shadow.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { EffectName = "Draven_BasicAttack_tar.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "C_BUFFBONE_GLB_CHEST_LOC", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
      } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Axes", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Miss, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_AI }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
          { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 0, DestVar = "Level" } },
          { Function = BBGetSpellEffect, Params = { DestVar = "BonusPercent", Effect = 2, SpellName = "DravenSpinning", LevelVar = "Level" } },
          { Function = BBGetTotalAttackDamage, Params = { TargetVar = "Owner", DestVar = "TotalAD" } },
          { Function = BBMath, Params = { Src1Var = "TotalAD", Src1Value = 0, Src2Var = "BonusPercent", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Bonus" } },
          { Function = BBMath, Params = { Src1Var = "Bonus", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVar = "Bonus" } },
          { Function = BBMath, Params = { Src1Var = "DamageAmount", Src1Value = 0, Src2Var = "Bonus", Src2Value = 0, MathOp = MO_ADD, DestVar = "DamageAmount" } },
          { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "DravenSkin" } },
          { Function = BBIf, Params = { Src1Var = "DravenSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
            { Function = BBSpellEffectCreate, Params = { EffectName = "draven_q_tar_shadow.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
          } },
          { Function = BBElse, Params = {}, SubBlocks = {
            { Function = BBSpellEffectCreate, Params = { EffectName = "draven_q_tar.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
          } },
          -- An axe caught during the windup leaves as DravenAttackP_RQ: its hit draws the base impact once more, whatever the skin (Riot's replays: twice
          -- in 68 hits of 625 in 1.0.0.151, beside the skin's own in 22 of 300 with Soul Reaver in 1.0.0.148).
          { Function = BBIf, Params = { Src1Var = "AxeCaughtInSwing", Src1VarTable = "CharVars", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
            { Function = BBSpellEffectCreate, Params = { EffectName = "draven_q_tar.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
          } },
          { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "OwnerLevel" } },
          { Function = BBMath, Params = { Src1Var = "OwnerLevel", Src1Value = 0, Src2Value = 4, MathOp = MO_MULTIPLY, DestVar = "DotTotal" } },
          { Function = BBMath, Params = { Src1Var = "DotTotal", Src1Value = 0, Src2Value = 30, MathOp = MO_ADD, DestVar = "DotTotal" } },
          { Function = BBMath, Params = { Src1Var = "DotTotal", Src1Value = 0, Src2Value = 4, MathOp = MO_DIVIDE, DestVarTable = "NextBuffVars", DestVar = "TickDamage" } },
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "DravenDot", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatDehancer, Duration = 4, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
          { Function = BBSpellEffectCreate, Params = { EffectName = "draven_passive_tar.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
          { Function = BBGetSpellEffect, Params = { DestVar = "Flight", Effect = 0, DataField = "MissileFixedTravelTime", SpellName = "DravenSpinningReturn" } },
          { Function = BBPredictUnitPosition, Params = { UnitVar = "Owner", Time = 0, TimeVar = "Flight", PositionVar = "LandPos", MovingVar = "Moving" } },
          { Function = BBIf, Params = { Src1Var = "Moving", Value2 = false, CompareOp = CO_EQUAL }, SubBlocks = {
            { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 75, OffsetAngle = 0, PositionVar = "LandPos" } },
          } },
          { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "LandPos", SrcVar = "LandPos" } },
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "DravenSpinningReturnCatch", BuffAddType = BUFF_STACKS_AND_OVERLAPS, BuffType = BUFF_Internal, Duration = 0, DurationVar = "Flight", MaxStack = 10, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0.1, IsHiddenOnClient = true } },
          { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "TargetPos" } },
          { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
          { Function = BBSpawnMinion, Params = { Name = "DravenAxeLanding", Skin = "TestCubeRender", AiScript = "idle.lua", PosVar = "LandPos", Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = false, Invulnerable = true, MagicImmune = true, IgnoreCollision = true, Placemarker = true, VisibilitySize = 0, DestVar = "Landing", GoldRedirectTargetVar = "Owner" } },
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Landing", AttackerVar = "Owner", BuffName = "ExpirationTimer", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 2.6, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
          { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Landing", PosVar = "LandPos", EndPosVar = "LandPos", OverrideCastPosVar = "TargetPos", OverrideCastPosition = true, SlotType = ExtraSlots, SlotNumber = 3, OverrideForceLevel = 0, OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
        } },
      } },
    } },
  } },
}
-- Blood Rush (DravenFury) is Instacast in the 150 record (Flags 0x58804), and the client plays no clip of its own for an instant cast: the
-- server plays the record's AnimationName (Spell2) as the cast starts. Reconstruction: the RiotZed 4.17 kit (git.riotzed.com/RiotZed/
-- server-public, MIT) plays it so from the 4.14 traffic (A.castAnimation, blended, not locked); no 2012 source.
CharOnSpellCastBuildingBlocks = {
  { Function = BBGetCastInfo, Params = { DestVar = "SpellName", Info = GetSpellName } },
  { Function = BBIf, Params = { Src1Var = "SpellName", Value2 = "DravenFury", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell2", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
  } },
}
PreLoadBuildingBlocks = {
  { Function = BBPreloadSpell, Params = { Name = "cantattack" } },
  { Function = BBPreloadSpell, Params = { Name = "apbonusdamagetotowers" } },
  { Function = BBPreloadSpell, Params = { Name = "championchampiondelta" } },
  { Function = BBPreloadSpell, Params = { Name = "dravenpassive" } },
}
-- Tooltip numbers (the 150 client fills them from the script; read off Riot's 1.0.0.150/151 replays, SpellTooltipVariables of Draven's
-- own spellbook): Spinning Axe @f1@ = DravenSpinning's Effect2 % of his total attack damage (the bonus DravenSpinningAttack deals),
-- Stand Aside (+@f1@) = 0.5 bonus attack damage and Whirling Death (+@f1@) = 1.1 (Riot's two series are exactly 1 : 2.2 in 327 samples).
-- Without these writes the client shows +0 whatever Draven owns.
UpdateSelfBuffActionsBuildingBlocks = {
  { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "BonusAD" } },
  { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Value = 0.5, MathOp = MO_MULTIPLY, DestVar = "EBonus" } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "EBonus", Index = 1, SlotNumber = 2, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Value = 1.1, MathOp = MO_MULTIPLY, DestVar = "RBonus" } },
  { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "RBonus", Index = 1, SlotNumber = 3, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 0, DestVar = "QLevel" } },
  { Function = BBIf, Params = { Src1Var = "QLevel", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "QPercent", Effect = 2, SpellName = "DravenSpinning", LevelVar = "QLevel" } },
    { Function = BBGetTotalAttackDamage, Params = { TargetVar = "Owner", DestVar = "TotalAD" } },
    { Function = BBMath, Params = { Src1Var = "TotalAD", Src1Value = 0, Src2Var = "QPercent", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "QBonus" } },
    { Function = BBMath, Params = { Src1Var = "QBonus", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVar = "QBonus" } },
    { Function = BBSetSpellToolTipVar, Params = { Value = 0, ValueVar = "QBonus", Index = 1, SlotNumber = 0, SlotType = SpellSlots, SlotBook = SPELLBOOK_CHAMPION, TargetVar = "Owner" } },
  } },
}
