-- NOT RETAIL. Shadow Walk, Evelynn's innate, 1.0.0.150 (remade in 1.0.0.143, re-stealth delay 8 -> 6 s in 1.0.0.144). Casting a spell,
-- attacking, dealing damage or taking damage reveals her for 6 s (ShadowWalkRevealedDebuff); when that timer is gone she becomes stealthed
-- again (the EvelynnStealthMarker buff). She also starts the game revealed for 6 s, and is revealed for 6 s when she comes back to life.
-- Dark Frenzy's cooldown is refreshed when she kills or assists on an enemy champion (1.0.0.143 notes).
-- Her basic attacks mark their target with EvelynnHateSpikeMarker for 4 s: Hate Spike prefers a marked unit ("prioritizes targets she recently
-- attacked", 1.0.0.143 notes). The 4 s length is this file's choice: no source gives it.
local Reveal = {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ShadowWalkRevealedDebuff",
  BuffAddType = BUFF_RENEW_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 6,
  BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}}
local Unstealth = {Function = BBSpellBuffRemove, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "EvelynnStealthMarker", ResetDuration = 0}}
local Refresh = {Function = BBIf, Params = {Src1Var = "Target", CompareOp = CO_IS_TYPE_HERO}, SubBlocks = {
  {Function = BBSetSlotSpellCooldownTime, Params = {SrcValue = 0, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 1,
    OwnerVar = "Owner"}},
}}
OnBuffActivateBuildingBlocks = {Reveal}
BuffOnUpdateActionsBuildingBlocks = {
  {Function = BBIf, Params = {Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD}, SubBlocks = {
    {Function = BBIfNotHasBuff, Params = {OwnerVar = "Owner", CasterVar = "Owner", BuffName = "ShadowWalkRevealedDebuff"}, SubBlocks = {
      {Function = BBIfNotHasBuff, Params = {OwnerVar = "Owner", CasterVar = "Owner", BuffName = "EvelynnStealthMarker"}, SubBlocks = {
        -- Riot typed it BUFF_CombatEnchancer (196 of 196 adds), not BUFF_Invisibility.
        {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "EvelynnStealthMarker", BuffAddType = BUFF_REPLACE_EXISTING,
          StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
          TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
      }},
    }},
  }},
}
BuffOnPreAttackBuildingBlocks = {Unstealth, Reveal}
BuffOnSpellCastBuildingBlocks = {Unstealth, Reveal}
BuffOnHitUnitBuildingBlocks = {
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Target", AttackerVar = "Owner", BuffName = "EvelynnHateSpikeMarker", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 4, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true}},
}
BuffOnDealDamageBuildingBlocks = {
  {Function = BBIf, Params = {Src1Var = "DamageAmount", Value2 = 0, CompareOp = CO_GREATER_THAN}, SubBlocks = {Unstealth, Reveal}},
}
BuffOnTakeDamageBuildingBlocks = {
  {Function = BBIf, Params = {Src1Var = "DamageAmount", Value2 = 0, CompareOp = CO_GREATER_THAN}, SubBlocks = {Unstealth, Reveal}},
}
BuffOnDeathBuildingBlocks = {Unstealth}
BuffOnResurrectBuildingBlocks = {Reveal}
BuffOnKillBuildingBlocks = {Refresh}
BuffOnAssistBuildingBlocks = {Refresh}
