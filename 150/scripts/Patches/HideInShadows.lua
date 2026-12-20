-- NOT RETAIL. HideInShadows, Ambush (Q) (1.0.0.132 script) with the 1.0.0.143 rework (patch notes 1.0.0.143, riftpatchnotes.com; wiki
-- Twitch/Patch_history V1.0.0.143; the 150 tooltip): after a delay Twitch is invisible for 4/5/6/7/8 s (Effect2 of the player's 150 spell data,
-- 132: 10-50 s) with 20% movement speed, and on coming out gains Effect1 percent attack speed for 5 seconds (132: attack speed while
-- invisible, then twice the time spent invisible, at most 10 s). The cooldown it sets on coming out is 16 s (132: 11). The delay is
-- HideInShadows_internal (its own patch).
-- The stealth buff also carries twitch_invis_stealth.troy, bound to Twitch with no target, killed with the buff: Riot's 1.0.0.151 traffic (replays,
-- 94 casts; 151 changed only Ambush's tooltip) sends it with every HideInShadows buff; neither the 132 script nor the 150 stub names it (the 150
-- particle list has it).
Patches = {
  -- Invisible for Effect2 seconds.
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "StealthDuration", DestVarTable = "NextBuffVars" },
    Block = { Function = BBGetSpellEffect, Params = { DestVar = "StealthDuration", DestVarTable = "NextBuffVars", Effect = 2 } } },
  -- The delay before it lasts at most 3 s while Twitch takes damage (V1.0.0.143: "reduced to 3 seconds from 5").
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "HideInShadows_internal" }, Set = { Duration = 3 } },
  -- Cooldown 16 s once he is seen again (V1.0.0.143: "increased to 16 seconds from 11").
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "BaseCooldown" }, Set = { SrcValue = 16 } },
  -- The attack speed bonus lasts 5 s ("for 5 seconds after coming out of invisibility"), not twice the time spent invisible.
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBMath", Where = { DestVar = "TimeSinceLast", MathOp = "MO_MIN" },
    Block = { Function = BBSetVarInTable, Params = { DestVar = "TimeSinceLast", SrcValue = 5 } } },
  -- The add sums its Duration (0.5) and TimeSinceLast; Riot's BuffAdd2 of HideInShadowsBuff carries 5.0 s (151 replays, 111 of 111).
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "HideInShadowsBuff" }, Set = { Duration = 0 } },
  -- While invisible: 20% movement speed in place of the attack speed ("gains 20% movement speed", notes 1.0.0.143).
  { Global = "BuffOnUpdateStatsBuildingBlocks", Function = "BBIncStat", Where = { Stat = "IncPercentAttackSpeedMod" },
    Block = { Function = BBIncStat, Params = { Stat = IncPercentMovementSpeedMod, TargetVar = "Owner", Delta = 0.2 } } },
  { Global = "OnBuffActivateBuildingBlocks", Append = {
    { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "twitch_invis_stealth.troy", Flags = 0, EffectIDVar = "Stealth150",
      EffectIDVarTable = "InstanceVars", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false } },
  } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
    { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Stealth150", EffectIDVarTable = "InstanceVars" } },
  } },
}
