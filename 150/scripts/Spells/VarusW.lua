-- Varus, Blighted Quiver (W), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- Passive, on Varus from his character script (the buff named after the release's stub). Once the skill has a rank, each attack deals
-- Effect1 + Coefficient * AP magic damage and adds a stack of Blight (VarusWDebuff, Effect3 seconds, at most Effect4 stacks). Piercing
-- Arrow, Hail of Arrows and Chain of Corruption detonate the stacks: Effect2 + Coefficient2 * AP percent of the target's maximum health
-- per stack, as magic damage, at most 360 against monsters (1.0.0.150 tooltip; VarusWDetonate). The on-hit effect is VarusWHit (the 1.0.0.150
-- stub preloads it).
-- The data marks the spell a toggle (IsToggleSpell) and has an Effect5; the release had no active part, so neither is used.
BuffOnHitUnitBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Miss, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBGetSlotSpellInfo, Params = { DestVar = "WLevel", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
          OwnerVar = "Owner", Function = GetSlotSpellLevel } },
    { Function = BBIf, Params = { Src1Var = "WLevel", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Owner", Src2Var = "Target", CompareOp = CO_DIFFERENT_TEAM }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
          { Function = BBGetSpellEffect, Params = { DestVar = "OnHit", SpellName = "VarusW", Effect = 1, LevelVar = "WLevel" } },
          { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "VarusW", DataField = "Coefficient" } },
          { Function = BBApplyDamage, Params = { AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Target", Damage = 0,
              DamageVar = "OnHit", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_PROC, PercentOfAttack = 1, SpellDamageRatio = 0,
              SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
          { Function = BBGetTeamID, Params = { TargetVar = "Owner", DestVar = "TeamID" } },
          { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "VarusWHit.troy", Flags = 0, EffectIDVar = "Fx",
              TargetObjectVar = "Target", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
                FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false } },
          { Function = BBGetSpellEffect, Params = { DestVar = "Duration", SpellName = "VarusW", Effect = 3, LevelVar = "WLevel" } },
          { Function = BBGetSpellEffect, Params = { DestVar = "MaxStacks", SpellName = "VarusW", Effect = 4, LevelVar = "WLevel" } },
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "VarusWDebuff", BuffAddType = BUFF_STACKS_AND_RENEWS,
              StacksExclusive = true, BuffType = BUFF_CombatDehancer, MaxStack = 0, MaxStackVar = "MaxStacks", NumberOfStacks = 1, Duration = 0,
              DurationVar = "Duration", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
        } },
      } },
    } },
  } },
}
