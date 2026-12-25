-- NOT RETAIL. IreliaGatotsuDash, the dash of Bladesurge (Q) (1.0.0.132 script).
-- Riot's server sends the dash with its path starting 0.05 s into the move (nine 1.0.0.150-152 replays: 493 of 511 dashes, 48 of 48 in the
-- 1.0.0.150 one that shows them), so the client draws Irelia at her target 0.05 s sooner than with a path from her own place. The dash itself, its
-- speed and its hit are unchanged.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBMove", Set = { Riot150PathLead = 0.05 } },
}
