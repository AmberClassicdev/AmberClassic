-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Elise left Spider Form: the spiderling fades to nothing in 1.25 s under EliseSpiderlingFadeOut2 (1 s), which ends it. Riot's 1.0.0.150/151
-- traffic (replays of 150/replays): this buff (Aura, 100 s, Elise its caster) in Human Form's own frame on every spiderling (EliseR adds it), then
-- on the spiderling's next pass, 0 to 0.26 s later (407 of them), EliseSpiderlingFadeOut2, the fade (1.25 s, 0) and this buff's removal.
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBSetBuffCasterUnit, Params = { CasterVar = "Elise" } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Elise", BuffName = "EliseSpiderlingFadeOut2", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Aura, Duration = 1, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
  { Function = BBPushCharacterFade, Params = { TargetVar = "Owner", FadeAmount = 0, fadeTime = 1.25, IDVar = "ID", IDVarTable = "InstanceVars" } },
  { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
}
