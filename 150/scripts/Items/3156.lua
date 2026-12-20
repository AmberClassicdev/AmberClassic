-- NOT RETAIL. Maw of Malmortius (1.0.0.150). UNIQUE Passive: magic damage that would leave the holder under 30% Health first gives a
-- shield that absorbs 400 magic damage for 5 seconds (60 second cooldown). UNIQUE Passive: +1 Attack Damage for every 2.5% of maximum
-- Health missing. Numbers: the item's description in the 1.0.0.150 client text. The shield is the 1.0.0.132 Hexdrinker buff and HexdrinkerTimer its cooldown (the release's stub preloads both,
-- read from the 132 scripts), armed as the 132 Hexdrinker arms it with this item's amount and duration; the Attack Damage is the
-- release's hidden buff PhaseBladeBuff (Spells/PhaseBladeBuff.lua).
-- Riot's replays (151, Hexdrinker and Maw): the shield's birth sends hexTech_dmg_shield_birth with onHit_01/02 (the 132 Hexdrinker item does
-- the same) and a 60 s SetCooldown on the item's slot, the cooldown shown on the item (patch notes V1.0.0.146) instead of HexdrinkerTimerCD.
UpdateSelfBuffActionsBuildingBlocks = {
  { Function = BBExecutePeriodically, Params = { TimeBetweenExecutions = 9, TrackTimeVar = "LastWindow", TrackTimeVarTable = "InstanceVars", ExecuteImmediately = true }, SubBlocks = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "PhaseBladeBuff", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 10, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  } },
}
ItemOnPreDamageBuildingBlocks = {
  { Function = BBIfNotHasBuff, Params = { OwnerVar = "Owner", CasterVar = "Owner", BuffName = "HexdrinkerTimer" }, SubBlocks = {
    { Function = BBIfNotHasBuff, Params = { OwnerVar = "Owner", CasterVar = "Owner", BuffName = "Hexdrinker" }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "DamageType", Value2 = MAGIC_DAMAGE, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "DamageAmount", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
          { Function = BBGetPAROrHealth, Params = { DestVar = "Health", OwnerVar = "Owner", Function = GetHealth, PARType = PAR_MANA } },
          { Function = BBGetPAROrHealth, Params = { DestVar = "MaxHealth", OwnerVar = "Owner", Function = GetMaxHealth, PARType = PAR_MANA } },
          { Function = BBMath, Params = { Src1Var = "Health", Src2Var = "DamageAmount", Src1Value = 0, Src2Value = 0, DestVar = "After", MathOp = MO_SUBTRACT } },
          { Function = BBMath, Params = { Src1Var = "After", Src2Var = "MaxHealth", Src1Value = 0, Src2Value = 0, DestVar = "AfterPercent", MathOp = MO_DIVIDE } },
          { Function = BBIf, Params = { Src1Var = "AfterPercent", Value2 = 0.3, CompareOp = CO_LESS_THAN }, SubBlocks = {
            { Function = BBSetVarInTable, Params = { DestVar = "ShieldHealth", SrcValue = 400 } },
            { Function = BBIf, Params = { Src1Var = "ShieldHealth", Src2Var = "DamageAmount", CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
              { Function = BBMath, Params = { Src1Var = "ShieldHealth", Src2Var = "DamageAmount", Src1Value = 0, Src2Value = 0, DestVar = "ShieldHealth", DestVarTable = "NextBuffVars", MathOp = MO_SUBTRACT } },
              { Function = BBSetVarInTable, Params = { DestVar = "DamageAmount", SrcValue = 0 } },
            } },
            { Function = BBElse, Params = {}, SubBlocks = {
              { Function = BBMath, Params = { Src1Var = "DamageAmount", Src2Var = "ShieldHealth", Src1Value = 0, Src2Value = 0, DestVar = "DamageAmount", MathOp = MO_SUBTRACT } },
              { Function = BBSetVarInTable, Params = { DestVar = "ShieldHealth", DestVarTable = "NextBuffVars", SrcValue = 0 } },
            } },
            { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "Hexdrinker", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1, Duration = 5, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
            { Function = BBSetSlotSpellCooldownTimeVer2, Params = { OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = InventorySlots, SlotNumber = 0, SlotNumberVar = "Slot", Src = 60, BroadcastEvent = false } },
            { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "HexdrinkerTimer", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 60, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
            { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "hexTech_dmg_shield_birth.troy", Flags = 0, EffectIDVar = "Birth", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true } },
            { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "hexTech_dmg_shield_onHit_01.troy", Flags = 0, EffectIDVar = "Hit1", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true } },
            { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "hexTech_dmg_shield_onHit_02.troy", Flags = 0, EffectIDVar = "Hit2", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true } },
          } },
        } },
      } },
    } },
  } },
}
