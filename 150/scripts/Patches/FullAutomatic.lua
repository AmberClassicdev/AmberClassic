-- NOT RETAIL. FullAutomatic, Spray and Pray (R) (1.0.0.132 script) with the 1.0.0.143 rework (patch notes 1.0.0.143, riftpatchnotes.com; the 150
-- tooltip): for 7 s Twitch's attacks are piercing bolts, with no count of attacks (132: 5/6/7 attacks within 12 s). The bonus attack damage
-- (20/28/36) and range (300) are BbScriptOverridesLine rows; the falloff per target is SprayAndPrayAttack's patch, which reads the hit count
-- this buff clears at each launch (CharVars SprayHits). The 132 stack counter TwitchSprayAndPray is not used: the 150 client does not load it.
Patches = {
  -- The buff lasts 7 s ("Lasts 7 seconds"); the counter buff is not added. Riot sends it as a visible CombatEnchancer buff (BuffAdd2 type 2,
  -- 7 s, not hidden: 151 replay 01793f40, 14 of 14 casts; the 151 notes do not touch Twitch's R), the 132 script's BUFF_Internal never goes out.
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { Duration = 12, BuffAddType = "BUFF_REPLACE_EXISTING" },
    Set = { Duration = 7, BuffType = BUFF_CombatEnchancer } },
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "TwitchSprayAndPray" }, Blocks = {} },
  -- Each launch starts a bolt: its hit count is cleared, and nothing counts attacks down.
  { Global = "BuffOnLaunchMissileBuildingBlocks", Function = "BBMath", Where = { DestVar = "numAttacks" },
    Blocks = { { Function = BBSetVarInTable, Params = { DestVar = "SprayHits", DestVarTable = "CharVars", SrcValue = 0 } } } },
  { Global = "BuffOnLaunchMissileBuildingBlocks", Function = "BBSpellBuffRemove", Where = { BuffName = "TwitchSprayAndPray" }, Blocks = {} },
  { Global = "BuffOnLaunchMissileBuildingBlocks", Function = "BBIf", Where = { Src1Var = "numAttacks" }, Blocks = {} },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellBuffRemoveStacks", Where = { BuffName = "TwitchSprayAndPray" }, Blocks = {} },
}
