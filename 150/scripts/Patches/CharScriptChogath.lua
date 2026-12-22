-- NOT RETAIL. CharScriptChogath (1.0.0.132 script), Vorpal Spikes as Riot's server played it on the 1.0.0.150 protocol.
-- Width: the 150 client has six spike records (Chogath ExtraSpell1-6, VorpalSpikesMissle to VorpalSpikesMissle6, each a wider line, tooltip
-- "Spikes grow wider as Cho'Gath gains Feast stacks"); the 132 script fires the first alone. Which record flies is read from the three
-- spectator replays of 1.0.0.151 that have Cho'Gath (LoLReplay, same protocol, no Cho'Gath change in the 151 notes; no 150 replay had
-- him then), MissileReplication names against the Feast count (BuffUpdateCount) and the Feast rank (UpgradeSpellAns):
--   rank 1, stacks 1-6: records 1 1 2 2 3 3;  rank 2, stacks 2-6: 2 3 3 4 5;  rank 3, stacks 3-6: 3 4 5 6.
-- That is the size Feast_internal adds (stacks x 0.07 / 0.11 / 0.15) in steps of 0.15, rounded up. Never seen and filled in by that same
-- rule: rank 2 with 1 stack (record 1), rank 3 with 1 and 2 stacks (records 1 and 2).
-- Start and aim: the volley leaves the ground 25 in front of him and flies toward the unit he attacks (the 132 script aims 550 straight
-- ahead of him and leaves the start to the client, which takes his head bone). All 308 volleys of the 1.0.0.150 replay and 1449 of the 1450
-- of the 151 ones have the launch position bit and that start; the aim is the position the attacked unit gives in its own attack packet.
-- Battlecast Prime Cho'Gath (skin 5; its particles and clips are in the 150 client, CharScriptChogath's 150 stub preloads
-- chogath_battlecast_vorpal_cas.troy): each volley plays the clip VorpalSpikes (PlayAnimation flags 0x80, 466 times in the two 151
-- replays with the skin) and draws Chogath_Battlecast_Vorpal_Cas.troy on L_ShoulderArmor and R_ShoulderArmor (466 pairs); learning the
-- spell plays VorpalShoulder (flags 0x01, with the UpgradeSpellAns in both replays). The other skins send neither.
-- His lines, also preloaded by that stub: Chogath_Battlecast_audio_revive.troy when he is back alive (4 respawns of 4, 2 ms after the
-- respawn packet) and Chogath_Battlecast_audio_level6.troy with level 6 (14 ms after the level packet), both bound to him without a bone,
-- in the one spectator replay with the skin (1.0.0.152). The two 1.0.0.151 player recordings show neither over ten respawns (why is not
-- known; the names are in the 150 stub). _level11, _level15 and _level18 were not seen: sent by the same rule.
Patches = {
  { Global = "CharOnHitUnitBuildingBlocks", Function = "BBSpellCast", Where = { FireWithoutCasting = true }, Blocks = {
    { Function = BBGetBuffCountFromCaster, Params = { CasterVar = "Owner", BuffName = "Feast", DestVar = "SpikeStacks", TargetVar = "Owner" } },
    { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "FeastRank", SpellbookType = SPELLBOOK_CHAMPION } },
    { Function = BBSetVarInTable, Params = { DestVar = "SpikeSlot", SrcValue = 0 } },
    { Function = BBIf, Params = { Src1Var = "FeastRank", Value2 = 3, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "SpikeStacks", Value2 = 1, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBMath, Params = { Src1Var = "SpikeStacks", Src1Value = 0, Src2Value = 1, MathOp = MO_SUBTRACT, DestVar = "SpikeSlot" } },
        { Function = BBMath, Params = { Src1Var = "SpikeSlot", Src1Value = 0, Src2Value = 5, MathOp = MO_MIN, DestVar = "SpikeSlot" } },
      } },
    } },
    { Function = BBElseIf, Params = { Src1Var = "FeastRank", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "SpikeStacks", Value2 = 6, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "SpikeSlot", SrcValue = 4 } } } },
      { Function = BBElseIf, Params = { Src1Var = "SpikeStacks", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "SpikeSlot", SrcValue = 3 } } } },
      { Function = BBElseIf, Params = { Src1Var = "SpikeStacks", Value2 = 3, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "SpikeSlot", SrcValue = 2 } } } },
      { Function = BBElseIf, Params = { Src1Var = "SpikeStacks", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "SpikeSlot", SrcValue = 1 } } } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "SpikeStacks", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "SpikeSlot", SrcValue = 2 } } } },
      { Function = BBElseIf, Params = { Src1Var = "SpikeStacks", Value2 = 3, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "SpikeSlot", SrcValue = 1 } } } },
    } },
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 25, OffsetAngle = 0, PositionVar = "SpikeStart" } },
    { Function = "Matched", Set = { SlotNumberVar = "SpikeSlot", PosVar = "Target", OverrideCastPosition = true, OverrideCastPosVar = "SpikeStart" } },
    { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "ChogathSkin" } },
    { Function = BBIf, Params = { Src1Var = "ChogathSkin", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBPlayAnimation, Params = { AnimationName = "VorpalSpikes", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Chogath_Battlecast_Vorpal_Cas.troy", Flags = 0, EffectIDVar = "SpikeLeft", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, BoneName = "L_ShoulderArmor" } },
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Chogath_Battlecast_Vorpal_Cas.troy", Flags = 0, EffectIDVar = "SpikeRight", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, BoneName = "R_ShoulderArmor" } },
    } },
  } },
  { Global = "CharOnMissBuildingBlocks", Function = "BBSpellCast", Where = { FireWithoutCasting = true }, Blocks = {
    { Function = BBGetBuffCountFromCaster, Params = { CasterVar = "Owner", BuffName = "Feast", DestVar = "SpikeStacks", TargetVar = "Owner" } },
    { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "FeastRank", SpellbookType = SPELLBOOK_CHAMPION } },
    { Function = BBSetVarInTable, Params = { DestVar = "SpikeSlot", SrcValue = 0 } },
    { Function = BBIf, Params = { Src1Var = "FeastRank", Value2 = 3, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "SpikeStacks", Value2 = 1, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBMath, Params = { Src1Var = "SpikeStacks", Src1Value = 0, Src2Value = 1, MathOp = MO_SUBTRACT, DestVar = "SpikeSlot" } },
        { Function = BBMath, Params = { Src1Var = "SpikeSlot", Src1Value = 0, Src2Value = 5, MathOp = MO_MIN, DestVar = "SpikeSlot" } },
      } },
    } },
    { Function = BBElseIf, Params = { Src1Var = "FeastRank", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "SpikeStacks", Value2 = 6, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "SpikeSlot", SrcValue = 4 } } } },
      { Function = BBElseIf, Params = { Src1Var = "SpikeStacks", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "SpikeSlot", SrcValue = 3 } } } },
      { Function = BBElseIf, Params = { Src1Var = "SpikeStacks", Value2 = 3, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "SpikeSlot", SrcValue = 2 } } } },
      { Function = BBElseIf, Params = { Src1Var = "SpikeStacks", Value2 = 2, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "SpikeSlot", SrcValue = 1 } } } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "SpikeStacks", Value2 = 5, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "SpikeSlot", SrcValue = 2 } } } },
      { Function = BBElseIf, Params = { Src1Var = "SpikeStacks", Value2 = 3, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "SpikeSlot", SrcValue = 1 } } } },
    } },
    { Function = BBGetPointByUnitFacingOffset, Params = { UnitVar = "Owner", Distance = 25, OffsetAngle = 0, PositionVar = "SpikeStart" } },
    { Function = "Matched", Set = { SlotNumberVar = "SpikeSlot", PosVar = "Target", OverrideCastPosition = true, OverrideCastPosVar = "SpikeStart" } },
    { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "ChogathSkin" } },
    { Function = BBIf, Params = { Src1Var = "ChogathSkin", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBPlayAnimation, Params = { AnimationName = "VorpalSpikes", ScaleTime = 0, TargetVar = "Owner", Loop = false, Blend = false, Lock = false } },
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Chogath_Battlecast_Vorpal_Cas.troy", Flags = 0, EffectIDVar = "SpikeLeft", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, BoneName = "L_ShoulderArmor" } },
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Chogath_Battlecast_Vorpal_Cas.troy", Flags = 0, EffectIDVar = "SpikeRight", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, BoneName = "R_ShoulderArmor" } },
    } },
  } },
  { Global = "CharOnLevelUpSpellBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "VorpalSpikes" }, Blocks = {
    { Function = "Matched" },
    { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "ChogathSkin" } },
    { Function = BBIf, Params = { Src1Var = "ChogathSkin", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBPlayAnimation, Params = { AnimationName = "VorpalShoulder", ScaleTime = 0, TargetVar = "Owner", Loop = true, Blend = true, Lock = false } },
    } },
  } },
  { Global = "CharOnResurrectBuildingBlocks", Append = {
    { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "ChogathSkin" } },
    { Function = BBIf, Params = { Src1Var = "ChogathSkin", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Chogath_Battlecast_audio_revive.troy", Flags = 0, EffectIDVar = "BattlecastAudio", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
    } },
  } },
  { Global = "CharOnLevelUpBuildingBlocks", Append = {
    { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "ChogathSkin" } },
    { Function = BBIf, Params = { Src1Var = "ChogathSkin", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "BattlecastLevel" } },
      { Function = BBIf, Params = { Src1Var = "BattlecastLevel", Value2 = 6, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Chogath_Battlecast_audio_level6.troy", Flags = 0, EffectIDVar = "BattlecastAudio", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
      } },
      { Function = BBElseIf, Params = { Src1Var = "BattlecastLevel", Value2 = 11, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Chogath_Battlecast_audio_level11.troy", Flags = 0, EffectIDVar = "BattlecastAudio", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
      } },
      { Function = BBElseIf, Params = { Src1Var = "BattlecastLevel", Value2 = 15, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Chogath_Battlecast_audio_level15.troy", Flags = 0, EffectIDVar = "BattlecastAudio", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
      } },
      { Function = BBElseIf, Params = { Src1Var = "BattlecastLevel", Value2 = 18, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Chogath_Battlecast_audio_level18.troy", Flags = 0, EffectIDVar = "BattlecastAudio", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
      } },
    } },
  } },
}
