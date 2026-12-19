-- NOT RETAIL. Vile Sting (TT_SpiderbossAttack2, AlternateName TTSpiderbossAttack2, the buff "Vile Sting"; game_spell_displayname "Melee1",
-- description "Vilemaw Melee Attack 1"; 1.0.0.150, the new Twisted Treeline), cast by Vilemaw's rotation (TT_ActionTimer, TT_ActionTimer2) at a
-- champion within the reach of its stings. The record: a strike at a unit with no missile (CastType 0, AnimationName Melee1); the stub preloads
-- tt_spider_hit_ground.troy and TT_SpiderbossAttackDebuff. It hits for Vilemaw's attack damage as physical attack damage and adds one stack of
-- Corrosion. Reconstruction: the damage is one attack's ("melee basic attacks", wiki below; the record holds no amount).
-- Corrosion (TT_SpiderbossAttackDebuff): "Being hit by its melee basic attacks will apply one stack, while his long ranged attacks apply 4 stacks
-- and his short ranged AoE slam attacks will apply 15 stacks"; "The debuff caps at 60 stacks" (LoL wiki, page Vilemaw, revisions of 19 and
-- 29 October 2012). Reconstruction: the stacks last 10 seconds, renewed by each hit (no source gives the duration).
TargetExecuteBuildingBlocks = {
  { Function = BBSpellEffectCreate, Params = { EffectName = "tt_spider_hit_ground.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "",
      Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false,
      FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBGetTotalAttackDamage, Params = { TargetVar = "Owner", DestVar = "Damage" } },
  { Function = BBApplyDamage, Params = { AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Target", Damage = 0, DamageVar = "Damage",
      DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_ATTACK, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 1,
      IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "TT_SpiderbossAttackDebuff", BuffAddType = BUFF_STACKS_AND_RENEWS,
      StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 60, NumberOfStacks = 1, Duration = 10, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = false } },
}
