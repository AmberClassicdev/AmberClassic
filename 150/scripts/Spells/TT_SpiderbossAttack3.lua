-- NOT RETAIL. Vile Sting (TT_SpiderbossAttack3, AlternateName TTSpiderbossAttack3, the buff "Vile Sting"; game_spell_displayname "Melee2",
-- description "Vilemaw Melee Attack 2"; 1.0.0.150, the new Twisted Treeline), the second of the pair of stings Vilemaw's rotation casts
-- (TT_ActionTimer, TT_ActionTimer2, TT_SpiderbossStingTimer) at a champion within reach. The record: a strike at a unit with no missile (CastType 0,
-- AnimationName Melee2, which the rotation overrides with the champion's aim); the stub preloads tt_spider_hit_ground.troy and
-- TT_SpiderbossAttackDebuff.
-- What Riot's server sent (replay 1.0.0.151 0b45a6be, two pairs at Galio, Ryze 220 behind him): 0.35 s after the cast, TT_Spider_Hit_Ground.troy
-- unbound at Galio's point, then the damage to Galio and to Ryze, physical, not an attack (no attack bit on the 0x62, no hit effect), each with
-- one more stack of Corrosion. So the sting breaks the ground at its champion and hits every enemy unit around that point for Vilemaw's attack
-- damage. Reconstruction: the radius is 250 (Riot's second unit was 220 away; no record of the 150 holds one).
-- Corrosion (TT_SpiderbossAttackDebuff): "Being hit by its melee basic attacks will apply one stack, while his long ranged attacks apply 4 stacks
-- and his short ranged AoE slam attacks will apply 15 stacks"; "The debuff caps at 60 stacks" (LoL wiki, page Vilemaw, revisions of 19 and
-- 29 October 2012). The stacks last 4 seconds, renewed by each hit (Riot: every BuffAdd2 and BuffUpdateCount of the replay carries 4.0).
TargetExecuteBuildingBlocks = {
  { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "HitPos" } },
  { Function = BBSpellEffectCreate, Params = { EffectName = "TT_Spider_Hit_Ground.troy", BindObjectVar = "Nothing", PosVar = "HitPos", TargetObjectVar = "Nothing",
      BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true,
      FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBGetTotalAttackDamage, Params = { TargetVar = "Owner", DestVar = "Damage" } },
  { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "HitPos", Range = 250,
      Flags = "AffectEnemies AffectMinions AffectHeroes ", IteratorVar = "Unit" }, SubBlocks = {
    { Function = BBApplyDamage, Params = { AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Unit", Damage = 0, DamageVar = "Damage",
        DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 1,
        IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "TT_SpiderbossAttackDebuff", BuffAddType = BUFF_STACKS_AND_RENEWS,
        StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 60, NumberOfStacks = 1, Duration = 4, BuffVarsTable = "NextBuffVars", TickRate = 0,
        CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
}
