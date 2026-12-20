-- Rengar, Thrill of the Hunt: an enemy champion his team sees while he hunts (see RengarR.lua). NOT RETAIL: written for Amberline.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Duration", RequiredVarTable = "InstanceVars" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  -- No Rengar_TeamIndicatorR (the stub preloads it): Riot's server never sent it (1.0.0.151 replays, 72 casts, 24 of them by an Order
  -- Rengar whose team's effects the spectator stream carries).
  { Function = BBAddUnitPerceptionBubble, Params = { TargetVar = "Owner", Radius = 50, TeamVar = "TeamID", DurationVar = "Duration",
      DurationVarTable = "InstanceVars", Duration = 0, RevealSteath = false, RevealSpecificUnitOnlyVar = "Owner", BubbleIDVar = "Bubble",
      BubbleIDVarTable = "InstanceVars" } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBRemovePerceptionBubble, Params = { BubbleIDVar = "Bubble", BubbleIDVarTable = "InstanceVars" } },
}
