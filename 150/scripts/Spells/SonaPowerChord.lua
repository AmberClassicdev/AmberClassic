-- NOT RETAIL. Power Chord ready, 1.0.0.150 (Sona's passive). Written for 150 in place of the 1.0.0.132 file, which it follows (the song's
-- attack spell in extra slot 3, 4 or 5 becomes her next attack), with one 150 change: the 1.0.0.143 notes say Power Chord "resets your
-- attack timer, so you can use it immediately", so the ready attack is cancelled with its timer reset (the 1.0.0.132 file kept the timer).
-- The override's end is the 1.0.0.132 scripts' as well; note that the 150 client ignores SetAutocastSpellSlot -1 (protocol thread).
OnBuffActivateBuildingBlocks = {
  {Function = BBSetDodgePiercing, Params = {TargetVar = "Owner", Value = true}},
  {Function = BBCancelAutoAttack, Params = {TargetVar = "Owner", Reset = true}},
  {Function = BBSetAutoAcquireTargets, Params = {TargetVar = "Owner", Value = false}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSetDodgePiercing, Params = {TargetVar = "Owner", Value = false}},
  {Function = BBSetAutoAcquireTargets, Params = {TargetVar = "Owner", Value = true}},
  {Function = BBSpellBuffRemove, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "SonaHymnofValorCheck", ResetDuration = 0}},
  {Function = BBSpellBuffRemove, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "SonaAriaofPerseveranceCheck", ResetDuration = 0}},
  {Function = BBSpellBuffRemove, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "SonaSongofDiscordCheck", ResetDuration = 0}},
  {Function = BBIfHasBuff, Params = {OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "SonaAriaOfPerseverance"}, SubBlocks = {
    {Function = BBOverrideAutoAttack, Params = {SpellSlot = 3, SlotType = ExtraSlots, OwnerVar = "Owner", AutoAttackSpellLevel = 1, CancelAttack = false}},
  }},
  {Function = BBIfHasBuff, Params = {OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "SonaHymnOfValor"}, SubBlocks = {
    {Function = BBOverrideAutoAttack, Params = {SpellSlot = 4, SlotType = ExtraSlots, OwnerVar = "Owner", AutoAttackSpellLevel = 1, CancelAttack = false}},
  }},
  {Function = BBIfHasBuff, Params = {OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "SonaSongOfDiscord"}, SubBlocks = {
    {Function = BBOverrideAutoAttack, Params = {SpellSlot = 5, SlotType = ExtraSlots, OwnerVar = "Owner", AutoAttackSpellLevel = 1, CancelAttack = false}},
  }},
  {Function = BBElse, Params = {}, SubBlocks = {
    {Function = BBOverrideAutoAttack, Params = {SpellSlot = 5, SlotType = ExtraSlots, OwnerVar = "Owner", AutoAttackSpellLevel = 1, CancelAttack = false}},
  }},
}
