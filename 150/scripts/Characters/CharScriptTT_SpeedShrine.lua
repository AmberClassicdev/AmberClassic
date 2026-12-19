-- NOT RETAIL. The new Twisted Treeline's speed shrine (1.0.0.150, TT_SpeedShrine, in the middle of the map): the 1.0.0.150 character
-- script ships without code. Written as the Crystal Scar's 1.0.0.132 CharScriptOdinSpeedShrine (the record names itself
-- game_character_displayname_OdinSpeedShrine): an invulnerable, rooted, untargetable unit that carries its aura, TT_SpeedShrine_Aura.
CharOnActivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetInvulnerable } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetRooted } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetTargetable } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanMove } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetGhosted } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetSuppressCallForHelp } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetIgnoreCallForHelp } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "TT_SpeedShrine_Aura", BuffAddType = BUFF_RENEW_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0,
    CanMitigateDuration = false, IsHiddenOnClient = false } },
}
