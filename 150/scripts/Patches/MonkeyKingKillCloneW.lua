-- NOT RETAIL. MonkeyKingKillCloneW (1.0.0.132 script: the 1.25 s between the burst of Wukong's decoy and its death) with the hold the decoy keeps.
-- MonkeyKingDecoyClone's OnBuffDeactivate clears SetCanAttack and SetCanMove as it adds this buff, but its stats hook writes the same two, and a
-- status a stats hook writes ends with its buff here (BbSpellHost.SetStatus): the decoy then swung at the nearest foe after its burst.
-- Riot's servers (43 bursts in the 1.0.0.150 and 151 replays): no attack and no path from the decoy between its burst and its death.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Append = {
    { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanAttack } },
    { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanMove } },
  } },
}
