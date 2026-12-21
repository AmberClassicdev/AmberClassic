-- NOT RETAIL. AkaliSmokeBomb (1.0.0.132 script): entering the shroud fades Akali once. The cloud's scan and AkaliSmokeBombInternal both run on
-- 0.25 s: when the scan came in the step the 0.25 s fade ends, our server renewed the fade as it turned into AkaliSBStealth, so
-- akali_invis_cas.troy was drawn a second time over the stealth, on each entry. Riot's server drew it once and gave the stealth 0.26 s later
-- (306 fades for 304 stealths, 1.0.0.150/151 replays). The scan leaves a fade that is already running alone.
Patches = {
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "AkaliSmokeBombInternal" }, Blocks = {
    { Function = BBIfNotHasBuff, Params = { OwnerVar = "Attacker", CasterVar = "Attacker", BuffName = "AkaliSmokeBombInternal" }, SubBlocks = {
      { Function = "Matched" },
    } },
  } },
}
