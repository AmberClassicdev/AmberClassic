-- Rengar, Thrill of the Hunt: an enemy champion his team sees while he hunts (see RengarR.lua). NOT RETAIL: written for Amberline.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Duration", RequiredVarTable = "InstanceVars" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  -- The mark Rengar sees on the champion he hunts: Rengar_TeamIndicatorR (red eye glow; the 1.0.0.150 stub of this buff preloads it), for Rengar alone,
  -- replaced every 0.26 s by RengarR.lua. Riot 4.17 did this with rengar_base_r_alert on the head bone (RiotZed kit.rengar.r-traffic); the
  -- August 2012 Spotlight (archive.org youtube-2N-0VSIob0M) shows the red glow. The 1.0.0.150/151 replays never carry it (73 casts).
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", BoneName = "C_BUFFBONE_GLB_HEAD_LOC", EffectName = "Rengar_TeamIndicatorR.troy", Flags = 0, EffectIDVar = "Mark",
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
