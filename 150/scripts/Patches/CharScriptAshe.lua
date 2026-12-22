-- NOT RETAIL. CharScriptAshe (1.0.0.132 script): the 1.0.0.150 stub also preloads AsheRunSpeed, her faster runs (Spells/AsheRunSpeed.lua).
Patches = {
  { Global = "CharOnActivateBuildingBlocks", Append = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "AsheRunSpeed", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
  } },
}
