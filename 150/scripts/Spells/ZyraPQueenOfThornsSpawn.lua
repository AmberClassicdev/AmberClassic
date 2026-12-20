-- Zyra, Rise of the Thorns: the death seed (see ZyraPQueenOfThorns.lua). NOT RETAIL: written for Amberline.
-- In the 1.0.0.150 files her plant form is drawn by units of its own, not by Zyra's body: the stub ZyraPQueenOfThorns preloads this buff,
-- and this buff's stub preloads the character ZyraThornPlant and the buff ZyraVengefulPlant. So the form leaves a seed (the ZyraSeed
-- character) where she fell, on which this buff sits; the seed grows the Vengeful Plant (a ZyraThornPlant carrying ZyraVengefulPlant).
-- Reconstruction, no 2012 source: the seed shown 2.5 times its size, the plant growing 1.72 s after her death and the seed's 8.25 s follow
-- Riot's 4.14 traffic in the RiotZed 4.17 kit (MIT, content/kits/authored/zyra.lua, brain/claims/kit.zyra.authored-policy.md).
OnBuffActivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { Status = SetTargetable, TargetVar = "Owner", SrcValue = false } },
  { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Start", SrcVar = "Now" } },
  { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Grown", SrcValue = 0 } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncScaleSkinCoef, Params = { OwnerVar = "Owner", Scale = 1.5 } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Grown", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
    { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Var = "Start", Src2VarTable = "InstanceVars", Src2Value = 0, MathOp = MO_SUBTRACT,
        DestVar = "Elapsed" } },
    { Function = BBIf, Params = { Src1Var = "Elapsed", Value2 = 1.72, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVarTable = "InstanceVars", DestVar = "Grown", SrcValue = 1 } },
      -- Only while the plant form lasts (a thorn fired at once ends it 1 s later, before the plant would grow).
      { Function = BBIfHasBuff, Params = { OwnerVar = "Attacker", AttackerVar = "Attacker", BuffName = "ZyraPQueenOfThorns" }, SubBlocks = {
        { Function = BBGetUnitPosition, Params = { UnitVar = "Owner", PositionVar = "SeedPos" } },
        { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
        { Function = BBSpawnMinion, Params = { Name = "VengefulPlant", Skin = "ZyraThornPlant", AiScript = "idle.lua", PosVar = "SeedPos",
            Team = TEAM_NEUTRAL, TeamVar = "TeamID", Stunned = true, Rooted = true, Silenced = true, Invulnerable = true, MagicImmune = true,
            IgnoreCollision = true, Placemarker = false, VisibilitySize = 0, DestVar = "Plant", GoldRedirectTargetVar = "Attacker" } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Plant", AttackerVar = "Attacker", BuffName = "ZyraVengefulPlant",
            BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 10,
            BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
      } },
    } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ExpirationTimer",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0.01,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
}
