-- NOT RETAIL. AhriTumbleMissile, Spirit Rush's bolts (1.0.0.132 script). The bolt's impact moved from the 132 record (HitEffectName) to the
-- unshipped 150 script, which Riot's server ran: Ahri_SpiritRush_tar.troy bound to the unit hit on its spine, aimed at it (99 times in the
-- 150/151 replays), and for Foxfire Ahri (skin 3, added after 132) Ahri_Fire_SpiritRush_tar.troy in its place (90 times; the particle is in
-- the client's Skins/Skin03 folder). The script draws it here; the record pass skips this spell (BbHookRouter.RecordHitNotSentByRiot).
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Append = {
    { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "AhriSkin" } },
    { Function = BBIf, Params = { Src1Var = "AhriSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "spine", EffectName = "Ahri_Fire_SpiritRush_tar.troy",
        Flags = 0, SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0,
        SendIfOnScreenOrDiscard = false } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "spine", EffectName = "Ahri_SpiritRush_tar.troy",
        Flags = 0, SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0,
        SendIfOnScreenOrDiscard = false } },
    } },
  } },
}
