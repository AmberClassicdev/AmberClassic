-- NOT RETAIL. Masochism, Dr. Mundo's E (1.0.0.132 script) with the 1.0.0.142 change (patch notes 1.0.0.142):
-- "Masochism no longer stops Dr. Mundo from using additional attack animations." The 132 script replaces his attack by the extra spell
-- DrMundoMasochismAttack while the buff runs (BBOverrideAutoAttack), so every swing was one spell with one animation. Riot's 1.0.0.150 server
-- no longer does: in the 1.0.0.150 and 1.0.0.151 replays of 150/replays Dr. Mundo casts Masochism 263 times and DrMundoMasochismAttack is
-- never announced (other replaced attacks are: PowerFistAttack 497 times, LeonaShieldOfDaybreakAttack 186), his swings under the buff are
-- plain attack packets. The attack damage bonus stays where the script has it (BuffOnUpdateStats).
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBOverrideAutoAttack", Blocks = {} },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBRemoveOverrideAutoAttack", Blocks = {} },
}
