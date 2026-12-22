-- NOT RETAIL. Swain's Decrepify, 1.0.0.150. The 150 spell is the 1.0.0.132 SwainBeam renamed (same particles, same raven, same
-- SwainBeam* buffs in its preloads, longer range); the 150 client keeps only those preloads. This script casts what SwainBeam's cast did:
-- a hidden raven (character SwainBeam) 100 in front of Swain, bound to the target by the 132 buff SwainBeam (the beam, its break range and
-- its visibility), and the 132 damage buffs SwainBeamDamage (champions) or SwainBeamDamageMinion / SwainBeamDamageMinionNashor (others),
-- all of which still run from the 132 scripts. Damage and slow come from this spell's 150 data: Effect1 is the damage each second (the 132
-- SwainBeamDamage ticks every second although its variable is named DamagePerHalfSecond; 150 tooltip: "per second"), Effect2 the slow
-- percent; 3 s as in 132 and in the 150 tooltip.
local Self = {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "SwainBeamSelf", BuffAddType = BUFF_REPLACE_EXISTING,
  StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 3.5, BuffVarsTable = "NextBuffVars", TickRate = 0,
  CanMitigateDuration = false}}
local Slow = {Function = BBSpellBuffAdd, Params = {TargetVar = "Target", AttackerVar = "Attacker", BuffName = "Slow", BuffAddType = BUFF_STACKS_AND_OVERLAPS,
  StacksExclusive = true, BuffType = BUFF_Slow, MaxStack = 100, NumberOfStacks = 1, Duration = 3, BuffVarsTable = "NextBuffVars", TickRate = 0,
  CanMitigateDuration = false}}
TargetExecuteBuildingBlocks = {
  {Function = BBGetPointByUnitFacingOffset, Params = {UnitVar = "Owner", Distance = 100, OffsetAngle = 0, PositionVar = "RavenPosition"}},
  {Function = BBGetTeamID, Params = {TargetVar = "Owner", DestVar = "TeamID"}},
  {Function = BBSpawnMinion, Params = {Name = "HiddenMinion", Skin = "SwainBeam", AiScript = "idle.lua", PosVar = "RavenPosition", Team = TEAM_ORDER,
    TeamVar = "TeamID", Stunned = false, Rooted = true, Silenced = false, Invulnerable = true, MagicImmune = true, IgnoreCollision = true,
    Placemarker = false, VisibilitySize = 0, DestVar = "Raven", GoldRedirectTargetVar = "Owner"}},
  {Function = BBGetSkinID, Params = {UnitVar = "Owner", SkinIDVar = "Skin"}}, -- the raven's buffs draw Swain's skin (Patches/SwainBeam.lua)
  {Function = BBSetVarInTable, Params = {DestVar = "SwainSkin", DestVarTable = "NextBuffVars", SrcVar = "Skin"}},
  {Function = BBGetSpellEffect, Params = {DestVar = "Slow", Effect = 2}},
  {Function = BBMath, Params = {Src1Var = "Slow", Src1Value = 0, Src2Value = -100, DestVar = "MoveSpeedMod", DestVarTable = "NextBuffVars", MathOp = MO_DIVIDE}},
  {Function = BBSetVarInTable, Params = {DestVar = "AttackSpeedMod", DestVarTable = "NextBuffVars", SrcValue = 0}},
  {Function = BBGetSpellEffect, Params = {DestVar = "DamagePerHalfSecond", DestVarTable = "NextBuffVars", Effect = 1}},
  {Function = BBIf, Params = {Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO}, SubBlocks = {
    {Function = BBSpellBuffAdd, Params = {TargetVar = "Target", AttackerVar = "Owner", BuffName = "SwainBeamDamage", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Damage, MaxStack = 1, NumberOfStacks = 1, Duration = 3, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false}},
    Self,
    Slow,
    {Function = BBSpellBuffAdd, Params = {TargetVar = "Raven", AttackerVar = "Target", BuffName = "SwainBeam", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 1, NumberOfStacks = 1, Duration = 3, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true}},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    Self,
    {Function = BBIfHasBuff, Params = {OwnerVar = "Target", AttackerVar = "Nothing", BuffName = "ResistantSkin"}, SubBlocks = {
      {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Target", BuffName = "SwainBeamDamageMinionNashor",
        BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 1, NumberOfStacks = 1, Duration = 3,
        BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false}},
    }},
    {Function = BBElse, Params = {}, SubBlocks = {
      {Function = BBSpellBuffAdd, Params = {TargetVar = "Target", AttackerVar = "Owner", BuffName = "SwainBeamDamageMinion", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 1, NumberOfStacks = 1, Duration = 3, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false}},
      Slow,
    }},
    {Function = BBSpellBuffAdd, Params = {TargetVar = "Raven", AttackerVar = "Target", BuffName = "SwainBeamMinion", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 1, NumberOfStacks = 1, Duration = 3, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false}},
  }},
}
