-- NOT RETAIL. The Hunt is On!, Rengar's side (1.0.0.150): KhazixHuntEnemy on Rengar, put there by Kha'Zix (KhazixPassive.lua). "Rengar must
-- kill Kha'Zix first to become the ultimate hunter. (Assists count.)" (150 tooltip): on a kill or assist on Kha'Zix, Rengar wins
-- KhazixHuntVictoryR, Kha'Zix gets KhazixHuntDefeatK, victory_glb.troy plays on Rengar and the hunt ends for both. The prize, Head of
-- Kha'Zix (item 3175) in place of the Bonetooth Necklace, belongs to Rengar's scripts; they can read KhazixHuntVictoryR.
local Victory = {Function = BBGetUnitSkinName, Params = {TargetVar = "Target", DestVar = "Victim"}}
local Won = {Function = BBIf, Params = {Src1Var = "Victim", Value2 = "Khazix", CompareOp = CO_EQUAL}, SubBlocks = {
    {Function = BBSpellBuffAdd, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "KhazixHuntVictoryR", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
    {Function = BBSpellBuffAdd, Params = {TargetVar = "Target", AttackerVar = "Owner", BuffName = "KhazixHuntDefeatK", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
    {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "victory_glb.troy", Flags = 0, EffectIDVar = "Victory",
      TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN,
      FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
    {Function = BBSpellBuffRemove, Params = {TargetVar = "Target", AttackerVar = "Target", BuffName = "KhazixHunt", ResetDuration = 0}},
    {Function = BBSpellBuffRemoveCurrent, Params = {TargetVar = "Owner"}},
}}
BuffOnKillBuildingBlocks = {Victory, Won}
BuffOnAssistBuildingBlocks = {Victory, Won}
