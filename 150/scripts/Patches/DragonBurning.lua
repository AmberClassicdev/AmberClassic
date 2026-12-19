-- NOT RETAIL. DragonBurning (1.0.0.132 script: the burn the Dragon's attack puts on its target, 15 true damage a second) with the 1.0.0.150 change
-- (patch notes V1.0.0.150, General: "The Dragon burning damage will no longer disrupt players from Recalling"). Recall, RecallImproved, OdinRecall
-- and OdinRecallImproved end the channel on any damage whose source type is not DAMAGESOURCE_PERIODIC (their BuffOnTakeDamage); the 132 burn
-- deals its tick as DAMAGESOURCE_PROC and so broke the channel. Reconstruction: the note gives the effect, not the means; the burn's tick is
-- dealt as a periodic damage here, the source type every recall script already lets through (the damage type and amount are unchanged).
Patches = {
  { Global = "BuffOnUpdateActionsBuildingBlocks", Function = "BBApplyDamage", Where = { SourceDamageType = "DAMAGESOURCE_PROC" },
    Set = { SourceDamageType = DAMAGESOURCE_PERIODIC } },
}
