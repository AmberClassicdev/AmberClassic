-- NOT RETAIL. CurseoftheSadMummy (1.0.0.132 script), the buff of Amumu's R. Sad Robot Amumu (skin 7, added after 132): the 1.0.0.150 stub
-- preloads amumu_sadrobot_ultwrap.troy beside cursebandages.troy and lists SpellFXOverrideSkins BadrobotAmumu. Riot's 1.0.0.151 server drew
-- CurseBandages.troy bound to the holder and aimed at it (replays, 33 of 35 casts, 114 effects, flags 0x20, no bone); no replay has Sad Robot, so the variant in place of the base wrap follows
-- what Riot's server did for the other skins added after 132 (Blackthorn Morgana's BlackShield.lua) and is a choice. Server torch taken
-- over as in BlackShield.lua.
-- Damage: 80% of the ability power on 1.0.0.150 (its tooltip and spell data, and the wiki of November 2012), not the 132 script's 100%.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBApplyDamage", Where = { SpellDamageRatio = 1 }, Count = 1, Set = { SpellDamageRatio = 0.8 } },
  { Global = "AutoBuffActivateEffect", Value = "" },
  { Global = "OnBuffActivateBuildingBlocks", Append = {
    { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "AmumuSkin150" } },
    { Function = BBIf, Params = { Src1Var = "AmumuSkin150", Value2 = 7, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", TargetObjectVar = "Owner", EffectName = "amumu_sadrobot_ultwrap.troy", Flags = 0, EffectIDVar = "SkinTorch150_1", EffectIDVarTable = "InstanceVars", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", TargetObjectVar = "Owner", EffectName = "CurseBandages.troy", Flags = 0, EffectIDVar = "SkinTorch150_1", EffectIDVarTable = "InstanceVars", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
    } },
  } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "SkinTorch150_1", EffectIDVarTable = "InstanceVars" } },
  } },
}
