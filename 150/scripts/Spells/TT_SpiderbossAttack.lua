-- NOT RETAIL. Webbing (TT_SpiderbossAttack, Data*Spell4 of TT_Spiderboss.inibin; game_spell_displayname "Webbing", description "Vilemaw Ranged
-- Attack"; 1.0.0.150, the new Twisted Treeline), cast by Vilemaw's rotation (TT_ActionTimer, TT_ActionTimer2) at a champion out of the reach of
-- its stings. The record makes it a homing web (CastType 1, MissileEffect TT_spider_mis.troy, MissileSpeed 1300, CastRange 1500) and the stub
-- preloads TT_SpiderbossAttackDebuff. It hits for Vilemaw's attack damage as physical attack damage and adds four stacks of Corrosion.
-- Reconstruction: the damage is one attack's (the wiki calls it one of Vilemaw's attacks; the record holds no amount).
-- Corrosion (TT_SpiderbossAttackDebuff): "Being hit by its melee basic attacks will apply one stack, while his long ranged attacks apply 4 stacks
-- and his short ranged AoE slam attacks will apply 15 stacks"; "The debuff caps at 60 stacks" (LoL wiki, page Vilemaw, revisions of 19 and
-- 29 October 2012). Reconstruction: the stacks last 10 seconds, renewed by each hit (no source gives the duration).
TargetExecuteBuildingBlocks = {
  { Function = BBGetTotalAttackDamage, Params = { TargetVar = "Owner", DestVar = "Damage" } },
  { Function = BBApplyDamage, Params = { AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Target", Damage = 0, DamageVar = "Damage",
      DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_ATTACK, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 1,
      IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "TT_SpiderbossAttackDebuff", BuffAddType = BUFF_STACKS_AND_RENEWS,
      StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 60, NumberOfStacks = 4, Duration = 10, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = false } },
}
