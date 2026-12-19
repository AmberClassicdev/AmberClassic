-- Varus, Chain of Corruption (R), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- A tendril (VarusRMissile, extra slot 4) flies toward the target point and stops on the first enemy champion: Effect1 + Coefficient * AP
-- magic damage, a root, and Blight detonates. For the root's time the corruption spreads from that champion to every other enemy champion
-- within 550 units (VarusRSpread): a tether latches on, and a champion still within 600 units of it half a second later takes the
-- same damage and root (VarusRTether) and spreads it on in turn, until no unstruck champion is in reach (a guide of September 2012
-- quoting the tooltip). A champion is struck once per cast (VarusRHit).
-- Sources: the 1.0.0.150 tooltip (2 s); V1.0.0.145 notes (spread range 550, tendril break range 600). Reconstruction: the half second
-- for the spread; VarusRSecondary's CastRadius (625) and Effect1-3 are not used (no source says what they are).
SelfExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 3, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
        OwnerVar = "Owner", Function = GetSlotSpellLevel } },
  { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
  { Function = BBFaceDirection, Params = { TargetVar = "Owner", LocationVar = "TargetPos" } },
  { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Nothing", PosVar = "TargetPos", EndPosVar = "TargetPos",
      OverrideCastPosition = false, SlotNumber = 4, SlotType = ExtraSlots, OverrideForceLevel = 0, OverrideForceLevelVar = "Level",
      OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false,
      UpdateAutoAttackTimer = false } },
}
