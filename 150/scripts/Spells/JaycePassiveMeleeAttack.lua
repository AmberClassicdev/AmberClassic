-- NOT RETAIL. Transform: Mercury Hammer's charge, 1.0.0.150. The first hammer hit after the transform deals JayceStanceGtH Effect5 magic damage
-- at Jayce's Transform rank (150 tooltip), then the charge ends. The glow on the hammer is the 150 file's own AutoBuffActivateEffect. As the
-- RiotZed public source records from 4.16 traffic, Jayce plays Melee_Passive (in the 150 model's blend file) when the charge starts and when
-- it ends, the hit shows jayce_charged_hit.troy (which this buff's 150 file preloads), and a structure takes neither (that source's rule).
-- Full Metal Jayce (skin 1) gets the _skn1 twin of an effect where the 150 files have one (the 150 file of the spell preloads both).
-- The start plays the clip looped, the end once (Riot's 1.0.0.151 server: PlayAnimation flags 0x81 at the start, 0x80 at the end; replays of
-- 151 games, Jayce has no change in 151).
-- While the charge waits, Jayce's attack is overridden with the spell JaycePassiveMeleeAttack (Jayce's ExtraSpell3, extra slot 2, cast slot 44;
-- its 150 record plays the Crit clip): Riot's 1.0.0.151 server sent the charged hammer attack as a cast of that spell (44 casts seen from
-- Jayce's team in the replays of 151 games, each with attack flag 1), as it sent the cannon's JaycePassiveRangedAttack (slot 45).
OnBuffActivateBuildingBlocks = {
  {Function = BBPlayAnimation, Params = {AnimationName = "Melee_Passive", TargetVar = "Owner", Loop = true, Blend = false, Lock = false}},
  {Function = BBOverrideAutoAttack, Params = {SpellSlot = 2, SlotType = ExtraSlots, OwnerVar = "Owner", AutoAttackSpellLevel = 1, CancelAttack = false}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBPlayAnimation, Params = {AnimationName = "Melee_Passive", TargetVar = "Owner", Blend = false, Lock = false}},
  {Function = BBRemoveOverrideAutoAttack, Params = {OwnerVar = "Owner", CancelAttack = false}},
}
-- The cast spell deals the hit: the attack's damage first, then the magic damage (Riot's 151 server sent the two ApplyDamage packets in that
-- order, attack 0x0C then magic 0x14, in 40 of the 44 casts), as the shipped JaxRelentlessAttack does for Jax's third attack.
-- The magic damage adds 0.4 of Jayce's ability power: the Coefficient of JayceStanceGtH's 150 record, which the tooltip does not print. The six
-- readable hits on champions with ability power in Riot's 1.0.0.151 replays are base + 0.4 AP (62 at 5 AP, 112 and 152 at 30), none the base alone.
TargetExecuteBuildingBlocks = {
  {Function = BBIf, Params = {Src1Var = "HitResult", Value2 = HIT_Dodge, CompareOp = CO_NOT_EQUAL}, SubBlocks = {
    {Function = BBIf, Params = {Src1Var = "HitResult", Value2 = HIT_Miss, CompareOp = CO_NOT_EQUAL}, SubBlocks = {
      {Function = BBGetStat, Params = {Stat = GetBaseAttackDamage, TargetVar = "Owner", DestVar = "BaseAttackDamage"}},
      {Function = BBApplyDamage, Params = {AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Target", Damage = 0,
        DamageVar = "BaseAttackDamage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_ATTACK, PercentOfAttack = 1,
        SpellDamageRatio = 0, PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
      {Function = BBSpellBuffRemove, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "JaycePassiveMeleeAttack", ResetDuration = 0}},
      {Function = BBIf, Params = {Src1Var = "Target", CompareOp = CO_IS_TYPE_AI}, SubBlocks = {
        {Function = BBIf, Params = {Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET}, SubBlocks = {
          {Function = BBGetSlotSpellInfo, Params = {DestVar = "RLevel", SpellSlotValue = 3, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
            OwnerVar = "Owner", Function = GetSlotSpellLevel}},
          {Function = BBGetSpellEffect, Params = {DestVar = "Damage", Effect = 5, SpellName = "JayceStanceGtH", LevelVar = "RLevel"}},
          {Function = BBApplyDamage, Params = {AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Target", Damage = 0,
            DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_PROC, PercentOfAttack = 1, SpellDamageRatio = 0.4,
            PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
          {Function = BBGetSkinID, Params = {UnitVar = "Owner", SkinIDVar = "JayceSkin"}},
          {Function = BBIf, Params = {Src1Var = "JayceSkin", Value2 = 1, CompareOp = CO_EQUAL}, SubBlocks = {
            {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Target", EffectName = "jayce_charged_hit_skn1.troy", Flags = 0, EffectIDVar = "Hit",
              TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
              FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
          }},
          {Function = BBElse, Params = {}, SubBlocks = {
            {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Target", EffectName = "jayce_charged_hit.troy", Flags = 0, EffectIDVar = "Hit",
              TargetObjectVar = "Target", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
              FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
          }},
        }},
      }},
    }},
  }},
}
