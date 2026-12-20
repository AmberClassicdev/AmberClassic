-- NOT RETAIL. KogMawIcathianSurprise (1.0.0.132 script, which still runs on 1.0.0.150) with the gameplay globals of the 1.0.0.150 release's own stub of
-- this script: IsDeathRecapSource = true. The stub ships no code, but it does set these, and the 1.0.0.132 script does not.
-- Patch notes V1.0.0.138 (Kog'Maw/Patch_history, wiki dump of November 2012): "No longer regenerates health in Icathian Surprise." The 132
-- script does nothing about regeneration; the buff's stat pass now takes the whole health regeneration away (IncPercentHPRegenMod -1, which the
-- engine floors at 0: HeroStats health regen x max(0, 1 + sum)).
Patches = {
  { Global = "IsDeathRecapSource", Value = true, New = true },
  { Global = "BuffOnUpdateStatsBuildingBlocks", Append = {
    { Function = BBIncStat, Params = { Stat = IncPercentHPRegenMod, TargetVar = "Owner", Delta = -1 } },
  } },
}
