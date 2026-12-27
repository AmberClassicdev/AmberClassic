-- NOT RETAIL. Nocturne's 1.0.0.132 character script: he carries NocturneUmbraBladesTooltip (Spells/NocturneUmbraBladesTooltip.lua) from the start of the
-- game, as on Riot's servers (two 1.0.0.151 replays; the buff's record and tooltip are in the 1.0.0.150 client).
Patches = {
  { Global = "CharOnActivateBuildingBlocks", Append = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "NocturneUmbraBladesTooltip", BuffAddType = BUFF_RENEW_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Aura, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars", TickRate = 0,
      CanMitigateDuration = false, IsHiddenOnClient = false } },
  } },
}
