-- NOT RETAIL. Tantrum (1.0.0.132 script). The impact moved from the 132 record (HitEffectName Tantrum_tar.troy) to the unshipped 150 script,
-- whose stub preloads tantrum_tar.troy and amumu_sadrobot_tantrum_tar.troy. Riot's 1.0.0.151 server drew Tantrum_tar.troy on each unit hit,
-- bound to it on its spine with no target unit (replays, 1113 effects, flags 0x20). The record pass skips this spell
-- (BbHookRouter.RecordHitNotSentByRiot). Sad Robot Amumu (skin 7, added after 132; the 150 stub lists SpellFXOverrideSkins BadrobotAmumu)
-- takes the _sadrobot_ variant in its place, as Riot's server did for the other skins added after 132 (Zombie Brand, Foxfire Ahri): no replay
-- has this skin, so the swap (and not both particles) is a choice.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Append = {
    { Function = BBGetSkinID, Params = { UnitVar = "Attacker", SkinIDVar = "AmumuSkin" } },
    { Function = BBIf, Params = { Src1Var = "AmumuSkin", Value2 = 7, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", BoneName = "spine", EffectName = "amumu_sadrobot_tantrum_tar.troy",
        Flags = 0, SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0,
        SendIfOnScreenOrDiscard = false } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", BoneName = "spine", EffectName = "Tantrum_tar.troy",
        Flags = 0, SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0,
        SendIfOnScreenOrDiscard = false } },
    } },
  } },
}
