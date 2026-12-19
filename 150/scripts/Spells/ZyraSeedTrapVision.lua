-- Zyra, Rampant Growth: an enemy champion who stepped on a seed (see ZyraSeed.lua). NOT RETAIL: written for Amberline.
-- Zyra's team sees the champion for the buff's 2 s (1.0.0.150 tooltip: "they will be revealed for 2 seconds"), through a perception
-- bubble on the champion, as RengarRTrack does.
OnBuffActivateBuildingBlocks = {
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBAddUnitPerceptionBubble, Params = { TargetVar = "Owner", Radius = 50, TeamVar = "TeamID", Duration = 2,
      RevealSteath = false, RevealSpecificUnitOnlyVar = "Owner", BubbleIDVar = "Bubble", BubbleIDVarTable = "InstanceVars" } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBRemovePerceptionBubble, Params = { BubbleIDVar = "Bubble", BubbleIDVarTable = "InstanceVars" } },
}
