-- NOT RETAIL. Webbing (TT_SpiderbossAttack, Data*Spell4 of TT_Spiderboss.inibin; game_spell_displayname "Webbing", description "Vilemaw Ranged
-- Attack"; 1.0.0.150, the new Twisted Treeline), cast by Vilemaw's rotation (TT_ActionTimer, TT_ActionTimer2) at a champion beyond the reach of
-- its stings. The record makes it a homing web (CastType 1, MissileEffect TT_spider_mis.troy, MissileSpeed 1300, CastRange 1500, OverrideCastTime
-- 0.35, AnimationName Attack1, which the rotation overrides with the champion's aim) and the stub preloads TT_SpiderbossAttackDebuff.
-- What Riot's server sent (replay 1.0.0.151 0b45a6be, two webs, at Ezreal and at Galio): the missile 0.35 s after the cast, then at the hit
-- TT_spider_tar.troy on the champion, four stacks of Corrosion and magic damage, not an attack (0x62 type 1, no attack bit): 64.5 to Ezreal, 43.9
-- to Galio, against 188 before armor for a Vile Sting of the same minutes. Reconstruction: the damage is half of Vilemaw's attack damage as magic
-- damage (94 before magic resistance, which fits Ezreal at about 46 and Galio, who builds it, at about 114; no record of the 150 holds one).
-- Corrosion (TT_SpiderbossAttackDebuff): "Being hit by its melee basic attacks will apply one stack, while his long ranged attacks apply 4 stacks
-- and his short ranged AoE slam attacks will apply 15 stacks"; "The debuff caps at 60 stacks" (LoL wiki, page Vilemaw, revisions of 19 and
-- 29 October 2012). The stacks last 4 seconds, renewed by each hit (Riot: every BuffAdd2 and BuffUpdateCount of the replay carries 4.0).
TargetExecuteBuildingBlocks = {
  { Function = BBGetTotalAttackDamage, Params = { TargetVar = "Owner", DestVar = "Attack" } },
  { Function = BBMath, Params = { Src1Var = "Attack", Src1Value = 0, Src2Value = 0.5, DestVar = "Damage", MathOp = MO_MULTIPLY } },
  { Function = BBApplyDamage, Params = { AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Target", Damage = 0, DamageVar = "Damage",
      DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0,
      IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "TT_SpiderbossAttackDebuff", BuffAddType = BUFF_STACKS_AND_RENEWS,
      StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 60, NumberOfStacks = 4, Duration = 4, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = false } },
}
