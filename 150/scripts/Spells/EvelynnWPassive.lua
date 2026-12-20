-- NOT RETAIL. Dark Frenzy's passive, 1.0.0.150 (kit remade in 1.0.0.143). Each of Evelynn's spells that hits an enemy champion adds one
-- stack (Hate Spike, Ravage, Agony's Embrace: see their files), up to EvelynnW Effect5 stacks, each lasting EvelynnW Effect2 seconds and
-- renewing the others. Each stack is EvelynnW Effect1 flat movement speed at her current W rank.
-- Each stack added draws evelynn_w_passive_0N.troy on bone root, N the count it reaches (preloaded by the 150 file). Riot's 1.0.0.151 traffic
-- (12 games with Evelynn, no 151 change to her): every add that raises the count sends one, in the frame of the add (two stacks from one
-- Ravage: _01 and _02 together), flags 0x20 on Evelynn; an add at four stacks only renews and sends none. Each stack is an instance in retail
-- and keeps its own glow until the buff ends, so the glows are kept by count and all removed at the end.
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBGetSlotSpellInfo, Params = {DestVar = "WLevel", SpellSlotValue = 1, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
    OwnerVar = "Owner", Function = GetSlotSpellLevel}},
  {Function = BBGetSpellEffect, Params = {DestVar = "Speed", Effect = 1, SpellName = "EvelynnW", LevelVar = "WLevel"}},
  {Function = BBIncStat, Params = {Stat = IncFlatMovementSpeedMod, TargetVar = "Owner", DeltaVar = "Speed", Delta = 0}},
}
OnBuffActivateBuildingBlocks = {
  {Function = BBGetBuffCountFromCaster, Params = {DestVar = "Count", TargetVar = "Owner", CasterVar = "Owner", BuffName = "EvelynnWPassive"}},
  {Function = BBIf, Params = {Src1Var = "Count", Value2 = 1, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "evelynn_w_passive_01.troy", Flags = 0, EffectIDVar = "Glow1",
        EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", BoneName = "root", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBIf, Params = {Src1Var = "Count", Value2 = 2, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "evelynn_w_passive_02.troy", Flags = 0, EffectIDVar = "Glow2",
        EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", BoneName = "root", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBIf, Params = {Src1Var = "Count", Value2 = 3, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "evelynn_w_passive_03.troy", Flags = 0, EffectIDVar = "Glow3",
        EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", BoneName = "root", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
  {Function = BBIf, Params = {Src1Var = "Count", Value2 = 4, CompareOp = CO_EQUAL}, SubBlocks = {
      {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "evelynn_w_passive_04.troy", Flags = 0, EffectIDVar = "Glow4",
        EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", BoneName = "root", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  }},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Glow1", EffectIDVarTable = "InstanceVars"}},
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Glow2", EffectIDVarTable = "InstanceVars"}},
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Glow3", EffectIDVarTable = "InstanceVars"}},
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Glow4", EffectIDVarTable = "InstanceVars"}},
}
