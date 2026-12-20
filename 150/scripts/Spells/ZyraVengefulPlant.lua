-- Zyra, Rise of the Thorns: the Vengeful Plant, the plant her form shows while it lasts (see ZyraPQueenOfThornsSpawn.lua). NOT RETAIL:
-- written for Amberline. On a ZyraThornPlant that cannot act or be targeted; Attacker is Zyra. The plant withers when her plant form
-- ends. Shown 1.25 times its size.
-- Reconstruction, no 2012 source: the size follows Riot's 4.14 traffic in the RiotZed 4.17 kit (MIT); there Riot's plant stayed until a few
-- seconds before her respawn, a time no script can read, so here it withers with the form (choice).
-- The 1.0.0.150 stub's AutoBuffActivateEffect, Temp_Zyra_Plant_Enrage.troy, is not in the 1.0.0.150 client and is not sent.
OnBuffActivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { Status = SetTargetable, TargetVar = "Owner", SrcValue = false } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBIncScaleSkinCoef, Params = { OwnerVar = "Owner", Scale = 0.25 } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBIfNotHasBuff, Params = { OwnerVar = "Attacker", CasterVar = "Attacker", BuffName = "ZyraPQueenOfThorns" }, SubBlocks = {
    { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "ExpirationTimer",
      BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0.01,
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
}
