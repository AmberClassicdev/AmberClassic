-- NOT RETAIL. PickACard (1.0.0.132 script) on the 1.0.0.150 Twisted Fate record. The script names its child spell by its place in the champion's extra spells, and
-- the 1.0.0.150 TwistedFate.inibin lists them in another order: 132 ExtraSpell1-8 = BlueCardAttack, GoldCardPreAttack, RedCardAttack,
-- GoldCardAttack, CardMasterStackAttack, BlueCardPreAttack, RedCardPreAttack, SealFateMissile; 150 ExtraSpell1-7 = BlueCardAttack,
-- RedCardAttack, GoldCardAttack, BlueCardPreAttack, RedCardPreAttack, GoldCardPreAttack, SealFateMissile. Each cast keeps the spell it
-- named in 132, at its 150 place (SlotNumber counts from 0).
-- Blue pre-attack 5 -> 3, red pre-attack 6 -> 4, gold pre-attack 1 -> 5.
Patches = {
  { Global = "BuffOnPreAttackBuildingBlocks", Function = "BBSpellCast", Where = { SlotNumber = 5 }, Set = { SlotNumber = 3 } },
  { Global = "BuffOnPreAttackBuildingBlocks", Function = "BBSpellCast", Where = { SlotNumber = 6 }, Set = { SlotNumber = 4 } },
  { Global = "BuffOnPreAttackBuildingBlocks", Function = "BBSpellCast", Where = { SlotNumber = 1 }, Set = { SlotNumber = 5 } },
}
