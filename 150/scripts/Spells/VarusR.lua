-- Varus, Chain of Corruption (R), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- A tendril (VarusRMissile, extra slot 4) flies toward the target point and stops on the first enemy champion: Effect1 + Coefficient * AP
-- magic damage, a root, and Blight detonates. For the root's time the corruption spreads from that champion to every other enemy champion
-- within VarusRSecondary's CastRadius (VarusRSpread): a tether latches on, and a champion still in reach half a second later takes the
-- same damage and root (VarusRTether). A champion is struck once per cast (VarusRHit).
-- Reconstruction (patch notes of the release, May 2012): the 2 s root, the half second for the spread; VarusRSecondary's Effect1-3 are
-- not used (no source says which of them is the root).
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
