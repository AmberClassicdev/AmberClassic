-- Rengar, Thrill of the Hunt: an enemy champion his team sees while he hunts (see RengarR.lua). NOT RETAIL: written for Amberline.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Duration", RequiredVarTable = "InstanceVars" } },
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  -- Rengar_TeamIndicatorR (the stub preloads it): the mark over the hunted champion, drawn for Rengar's team only.
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Rengar_TeamIndicatorR.troy", Flags = 0, EffectIDVar = "Mark",
      EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN,
      SpecificTeamOnlyOverrideVar = "TeamID", UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID",
      FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false, FacesTarget = false } },
  -- RengarRSkin (veins, heart, a heartbeat sound; Hunter Rengar, skin 1: RengarRSkin_skn1) on the hunted champion, drawn for him alone.
  -- Named by the 1.0.0.150 stubs RengarRTrackSkin and RengarRTrackSkin1 (both Destiny copies like RengarRTrack, so not sent as buffs);
  -- that the hunted champion is the one who sees it is a choice (Riot's 4.17 server warned the hunted with rengar_base_r_alert, RiotZed
  -- kit.rengar.r-traffic; nothing of 2012 says who saw RengarRSkin).
  { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "RengarSkin" } },
  { Function = BBIf, Params = { Src1Var = "RengarSkin", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "RengarRSkin_skn1.troy", Flags = 0, EffectIDVar = "Heart",
        EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = true, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false,
        FacesTarget = false } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "RengarRSkin.troy", Flags = 0, EffectIDVar = "Heart",
        EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN,
        UseSpecificUnit = true, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = false, FollowsGroundTilt = false,
        FacesTarget = false } },
  } },
  { Function = BBAddUnitPerceptionBubble, Params = { TargetVar = "Owner", Radius = 50, TeamVar = "TeamID", DurationVar = "Duration",
      DurationVarTable = "InstanceVars", Duration = 0, RevealSteath = false, RevealSpecificUnitOnlyVar = "Owner", BubbleIDVar = "Bubble",
      BubbleIDVarTable = "InstanceVars" } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Mark", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Heart", EffectIDVarTable = "InstanceVars" } },
  { Function = BBRemovePerceptionBubble, Params = { BubbleIDVar = "Bubble", BubbleIDVarTable = "InstanceVars" } },
}
