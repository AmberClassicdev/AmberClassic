-- NOT RETAIL. FizzJumpTwo (1.0.0.132 script): the leap's effect plays out. The script keeps two effects under the same id (Fizz_Jump_cas.troy, then
-- Fizz_Jump_WeaponGlow.troy) and removes neither; our server took the overwritten one down with the buff, about 0.4 s after the leap.
-- Riot's server never removed either (48 of 48 each, 1.0.0.150/151 replays), so the first keeps an id of its own.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "Fizz_Jump_cas.troy" }, Set = { EffectIDVar = "LeapEffect" } },
}
