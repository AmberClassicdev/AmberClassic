-- NOT RETAIL. Dark Frenzy's passive, 1.0.0.150 (kit remade in 1.0.0.143). Each of Evelynn's spells that hits an enemy champion adds one
-- stack (Hate Spike, Ravage, Agony's Embrace: see their files), up to EvelynnW Effect5 stacks, each lasting EvelynnW Effect2 seconds and
-- renewing the others. Each stack is EvelynnW Effect1 flat movement speed at her current W rank.
-- The glow for the stack count, evelynn_w_passive_01.troy to _04.troy on bone root (preloaded by the 150 file; which one for which count
-- follows the RiotZed public source's 4.17 traffic claim, kit.evelynn.w-effects-417), is swapped when the count changes.
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "WLevel", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
    OwnerVar = "Owner", Function = GetSlotSpellLevel}},
  {Function = BBGetSpellEffect, Params = {DestVar = "Speed", Effect = 1, SpellName = "EvelynnW", LevelVar = "WLevel"}},
  {Function = BBIncStat, Params = {Stat = IncFlatMovementSpeedMod, TargetVar = "Owner", DeltaVar = "Speed", Delta = 0}},
}
BuffOnUpdateActionsBuildingBlocks = {
  {Function = BBGetBuffCountFromCaster, Params = {DestVar = "Count", TargetVar = "Owner", CasterVar = "Owner", BuffName = "EvelynnWPassive"}},
  {Function = BBIf, Params = {Src1Var = "Count", Value2 = 4, CompareOp = CO_GREATER_THAN}, SubBlocks = {
    {Function = BBSetVarInTable, Params = {DestVar = "Count", SrcValue = 4}},
  }},
  {Function = BBIf, Params = {Src1Var = "Count", Src2Var = "Shown", Src2VarTable = "InstanceVars", CompareOp = CO_NOT_EQUAL}, SubBlocks = {
    {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Glow", EffectIDVarTable = "InstanceVars"}},
    {Function = BBSetVarInTable, Params = {DestVar = "Shown", DestVarTable = "InstanceVars", SrcVar = "Count"}},
    {Function = BBIf, Params = {Src1Var = "Count", Value2 = 1, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "evelynn_w_passive_01.troy", Flags = 0, EffectIDVar = "Glow",
        EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", BoneName = "root", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    }},
    {Function = BBIf, Params = {Src1Var = "Count", Value2 = 2, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "evelynn_w_passive_02.troy", Flags = 0, EffectIDVar = "Glow",
        EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", BoneName = "root", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    }},
    {Function = BBIf, Params = {Src1Var = "Count", Value2 = 3, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "evelynn_w_passive_03.troy", Flags = 0, EffectIDVar = "Glow",
        EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", BoneName = "root", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    }},
    {Function = BBIf, Params = {Src1Var = "Count", Value2 = 4, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "evelynn_w_passive_04.troy", Flags = 0, EffectIDVar = "Glow",
        EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", BoneName = "root", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    }},
  }},
}
OnBuffActivateBuildingBlocks = {
  {Function = BBSetVarInTable, Params = {DestVar = "Shown", DestVarTable = "InstanceVars", SrcValue = 0}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Glow", EffectIDVarTable = "InstanceVars"}},
}
