-- NOT RETAIL. Gate (1.0.0.132 script) on the 1.0.0.150 Twisted Fate record. The script names its child spell by its place in the champion's extra spells, and
-- the 1.0.0.150 TwistedFate.inibin lists them in another order: 132 ExtraSpell1-8 = BlueCardAttack, GoldCardPreAttack, RedCardAttack,
-- GoldCardAttack, CardMasterStackAttack, BlueCardPreAttack, RedCardPreAttack, SealFateMissile; 150 ExtraSpell1-7 = BlueCardAttack,
-- RedCardAttack, GoldCardAttack, BlueCardPreAttack, RedCardPreAttack, GoldCardPreAttack, SealFateMissile. Each cast keeps the spell it
-- named in 132, at its 150 place (SlotNumber counts from 0).
-- GoldCardPreAttack 1 -> 5: the cast of the script's else branch (Gate cast without the Destiny marker), on Twisted Fate himself.
-- Riot's 1.0.0.151 traffic (replays, 17 Gates; 151 changed only Pick a Card's tooltip) plays Spell4 on Twisted Fate as Gate starts (PlayAnimation
-- flags 0x21: loop and lock; the record's AnimationName is Spell3, which no packet shows) and stops it at the jump, 1.6 s later (StopAnimation
-- naming Spell4). The Gate buff, which runs from the cast to the jump, plays and releases it.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSpellCast", Where = { SlotNumber = 1 }, Set = { SlotNumber = 5 } },
  { Global = "OnBuffActivateBuildingBlocks", Append = {
    { Function = BBPlayAnimation, Params = { AnimationName = "Spell4", ScaleTime = 0, TargetVar = "Owner", Loop = true, Blend = true, Lock = true } },
  } },
  { Global = "OnBuffDeactivateBuildingBlocks", Append = {
    { Function = BBUnlockAnimation, Params = { OwnerVar = "Owner", Blend = true } },
  } },
}
