-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Blade Waltz: Fiora strikes Effect1 (5) times, a strike every 0.4 s (FioraDanceStrike's OverrideCastTime 0.3 + 0.1, the RiotZed 4.17
-- kit's spacing), untargetable and unable to move, attack or cast meanwhile (FioraDanceStatus). The first strike is on the target;
-- the next on a random enemy champion within 400 (CastRange) of her (the tooltip: "striking random champions"); the last returns to the first target when it lives within 800. Each strike
-- deals Effect2 (160/330/500) + 1.2 bonus attack damage physical damage; a unit struck before takes Effect3 (25)%. The 1.2 ratio is the
-- League of Legends wiki's patch history (wiki.leagueoflegends.com/en-us/Fiora/Patch_history: 120% bonus AD from release until V4.20,
-- when it became 90%); the 150 record's Coefficient (0.75) is not the tooltip's ratio (its @f1@ is script-computed). The 800 is a judgement.
TargetExecuteBuildingBlocks = {
  { Function = BBSpellEffectCreate, Params = { EffectName = "fiora_dance_cas.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
  { Function = BBGetSpellEffect, Params = { DestVarTable = "NextBuffVars", DestVar = "Strikes", Effect = 1 } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", Effect = 2 } },
  { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Owner", DestVar = "BonusAD" } },
  { Function = BBMath, Params = { Src1Var = "BonusAD", Src1Value = 0, Src2Value = 1.2, MathOp = MO_MULTIPLY, DestVar = "Bonus" } },
  { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Var = "Bonus", Src2Value = 0, MathOp = MO_ADD, DestVarTable = "NextBuffVars", DestVar = "Damage" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Repeat", Effect = 3 } },
  { Function = BBMath, Params = { Src1Var = "Repeat", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVarTable = "NextBuffVars", DestVar = "Repeat" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "First", SrcVar = "Target" } },
  { Function = BBGetSpellEffect, Params = { DestVarTable = "NextBuffVars", DestVar = "Range", Effect = 0, DataField = "CastRange" } },
  { Function = BBMath, Params = { Src1Var = "Strikes", Src1VarTable = "NextBuffVars", Src1Value = 0, Src2Value = 0.4, MathOp = MO_MULTIPLY, DestVar = "Duration" } },
  { Function = BBMath, Params = { Src1Var = "Duration", Src1Value = 0, Src2Value = 0.5, MathOp = MO_ADD, DestVar = "Duration" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "FioraDanceStatus", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Internal, Duration = 0, DurationVar = "Duration", MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0, IsHiddenOnClient = true } },
}
