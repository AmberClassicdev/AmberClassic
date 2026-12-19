-- NOT RETAIL. The Hunt is On!, Kha'Zix's side (1.0.0.150; the buff names, icons and texts are the 150 files'). KhazixPassive.lua adds it,
-- with KhazixHuntEnemy on the enemy Rengar, once both are level 16. "Kha'Zix must kill Rengar first to become the ultimate predator.
-- (Assists count.)" (150 tooltip): on a kill or assist on Rengar, Kha'Zix wins KhazixHuntVictoryK and one more evolution point (the League
-- of Legends wiki: "the fourth evolution point by being victorious in The Hunt is On!"), Rengar gets KhazixHuntDefeatR, victory_glb.troy
-- (preloaded by this buff's 150 file) plays on Kha'Zix and the hunt ends for both.
local Victory = {Function = BBGetUnitSkinName, Params = {TargetVar = "Target", DestVar = "Victim"}}
local Won = {Function = BBIf, Params = {Src1Var = "Victim", Value2 = "Rengar", CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixHuntVictoryK", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
    {Function = BBSpellBuffAdd, Params = {TargetVar = "Target", AttackerVar = "Owner", BuffName = "KhazixHuntDefeatR", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
    {Function = BBAddEvolvePoints, Params = {TargetVar = "Owner", Delta = 1}},
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "victory_glb.troy", Flags = 0, EffectIDVar = "Victory",
      TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    {Function = BBSpellBuffRemove, Params = {TargetVar = "Target", AttackerVar = "Owner", BuffName = "KhazixHuntEnemy", ResetDuration = 0}},
    {Function = BBSpellBuffRemoveCurrent, Params = {TargetVar = "Owner"}},
}}
BuffOnKillBuildingBlocks = {Victory, Won}
BuffOnAssistBuildingBlocks = {Victory, Won}
