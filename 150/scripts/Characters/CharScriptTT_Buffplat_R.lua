-- NOT RETAIL. The East Shadow Altar of the new Twisted Treeline (1.0.0.150, TT_Buffplat_R; its record: NoAutoAttack,
-- NoHealthBar, game_character_displayname_TTLantern "Shadow Altars"). The 1.0.0.150 character script ships without code. The altar is
-- a place, not a target: invulnerable, rooted and untargetable, as the Crystal Scar's 1.0.0.132 CharScriptOdinSpeedShrine makes its
-- shrine. Its capture is the engine's (TwistedTreelineScript).
CharOnActivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetInvulnerable } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetRooted } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetTargetable } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanMove } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetGhosted } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetSuppressCallForHelp } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetIgnoreCallForHelp } },
}
