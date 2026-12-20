-- Rengar, Thrill of the Hunt: an enemy champion his team sees while he hunts (see RengarR.lua). NOT RETAIL: written for Amberline.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Duration", RequiredVarTable = "InstanceVars" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  -- Rengar_TeamIndicatorR (the stub preloads it): the mark over the hunted champion, drawn for Rengar's team only.
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Rengar_TeamIndicatorR.troy", Flags = 0, EffectIDVar = "Mark",
      EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN,
      SpecificTeamOnlyOverrideVar = "TeamID", UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
      FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBAddUnitPerceptionBubble, Params = { TargetVar = "Owner", Radius = 50, TeamVar = "TeamID", DurationVar = "Duration",
      DurationVarTable = "InstanceVars", Duration = 0, RevealSteath = false, RevealSpecificUnitOnlyVar = "Owner", BubbleIDVar = "Bubble",
      BubbleIDVarTable = "InstanceVars" } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Mark", EffectIDVarTable = "InstanceVars" } },
  { Function = BBRemovePerceptionBubble, Params = { BubbleIDVar = "Bubble", BubbleIDVarTable = "InstanceVars" } },
}
