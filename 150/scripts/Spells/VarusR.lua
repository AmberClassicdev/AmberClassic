-- Varus, Chain of Corruption (R), as of 1.0.0.150. NOT RETAIL: written for Amberline (150/scripts/README.md).
-- A tendril (VarusRMissile, extra slot 4) flies toward the target point and stops on the first enemy champion: Effect1 + Coefficient * AP
-- magic damage, a root, and Blight detonates. For the root's time the corruption spreads from that champion to every other enemy champion
-- within 550 units (VarusRRoot): a tether latches on, and a champion still within 600 units of it 2 seconds later takes the
-- same damage and root (VarusRSecondary) and spreads it on in turn, until no unstruck champion is in reach (a guide of September 2012
-- quoting the tooltip). A champion is struck once per cast (VarusRImmune).
-- VarusRImmune lasts 30 s: longer than the longest chain (five champions, at most 4 s from one to the next, then the last root and its tendril:
-- 20 s), shorter than the shortest cooldown (90 s less 40 %: 54 s). At 3 s two champions side by side were struck in turn with no end.
-- Sources: the 1.0.0.150 tooltip (2 s); V1.0.0.145 notes (spread range 550, tendril break range 600); the 2 s before the spread: LoL
-- Wikia, Varus, rev 1429145 (2012-10-25, text unchanged since rev 971390 of 2012-08-17: "applying the same damage and immobilize if
-- it reaches them after 2 seconds"), and the current wiki (a target that stays in reach for 2 seconds is infected). VarusRSecondary's
-- CastRadius (625) and Effect1-3 are not used (no source says what they are).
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
