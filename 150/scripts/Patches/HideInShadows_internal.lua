-- NOT RETAIL. HideInShadows_internal, Ambush's delay (1.0.0.132 script) at 1.0.0.150: Twitch turns invisible once 1.25 s have passed without
-- him taking damage or casting (the 150 tooltip's Effect4; wiki Twitch/Patch_history V4.10 raises it "to 1.5 seconds from 1.25", so 1.25 stands
-- in 1.0.0.150; the 132 script waits 1.5 s). The 3 s limit is the buff's duration (HideInShadows patch).
Patches = {
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBIf", Where = { Src1Var = "TimeSinceLastHit", Value2 = 1.5 }, Set = { Value2 = 1.25 } },
  -- The 1.0.0.150 release's own stub of this script sets DoesntTriggerSpellCasts = true; the 1.0.0.132 script has no such global.
  { Global = "DoesntTriggerSpellCasts", Value = true, New = true },
}
