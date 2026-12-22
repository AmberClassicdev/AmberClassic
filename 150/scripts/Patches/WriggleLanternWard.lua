-- NOT RETAIL. WriggleLanternWard, a placed ward's own buff (1.0.0.132 script): the invisibility it adds after 2 s is SightWardStealth in Riot's 1.0.0.150
-- and 1.0.0.151 replays, not Stealth (Spells/SightWardStealth.lua says what differs).
Patches = {
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBSpellBuffAdd", Where = { BuffName = "Stealth" }, Set = { BuffName = "SightWardStealth" } },
}
