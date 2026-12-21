-- Rengar, Thrill of the Hunt: an enemy champion his team sees while he hunts (see RengarR.lua). NOT RETAIL: written for Amberline.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Duration", RequiredVarTable = "InstanceVars" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  -- The mark Rengar sees on the champion he hunts: Rengar_TeamIndicatorR (red eye glow, the stub preloads it), for Rengar alone. Source: his
  -- Champion Spotlight of 21 August 2012 (archive.org youtube-2N-0VSIob0M): a red glow on the enemy champion seen through the fog. Riot's
  -- 1.0.0.150/151 spectator replays never carry it (73 casts), so the choice rests on the video alone.
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Rengar_TeamIndicatorR.troy", Flags = 0, EffectIDVar = "Mark",
      EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Attacker", SpecificTeamOnly = TEAM_UNKNOWN,
      UseSpecificUnit = true, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false,
      FacesTarget = false } },
  { Function = BBAddUnitPerceptionBubble, Params = { TargetVar = "Owner", Radius = 50, TeamVar = "TeamID", DurationVar = "Duration",
      DurationVarTable = "InstanceVars", Duration = 0, RevealSteath = false, RevealSpecificUnitOnlyVar = "Owner", BubbleIDVar = "Bubble",
      BubbleIDVarTable = "InstanceVars" } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Mark", EffectIDVarTable = "InstanceVars" } },
  { Function = BBRemovePerceptionBubble, Params = { BubbleIDVar = "Bubble", BubbleIDVarTable = "InstanceVars" } },
}
