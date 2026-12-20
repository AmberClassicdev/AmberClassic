-- NOT RETAIL. FeralScream (1.0.0.132 script). Battlecast Prime Cho'Gath (skin 5; particles in the 150 client, preloaded by the 150 stub):
-- when the scream goes off Riot's server sent Chogath_Mecha_Scream_cas.troy at Cho'Gath, bound to nothing and facing the cast
-- (flags 0xA0), and Chogath_Mecha_Scream_SpeakersL_cas.troy / SpeakersR on BUFFBONE_CSTM_SPEAKER_L / _R (18 of 18 screams seen
-- from the start in the two 1.0.0.151 replays with the skin; same protocol, no Cho'Gath change in the 151 notes). The other skins send
-- none of them.
Patches = {
  { Global = "SelfExecuteBuildingBlocks", Append = {
    { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "ChogathSkin" } },
    { Function = BBIf, Params = { Src1Var = "ChogathSkin", Value2 = 5, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBGetCastSpellTargetPos, Params = { DestVar = "ScreamPos" } },
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Nothing", PosVar = "Owner", OrientTowardsVar = "ScreamPos", EffectName = "Chogath_Mecha_Scream_cas.troy", Flags = 0, EffectIDVar = "Scream", TargetObjectVar = "Nothing", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, FacesTarget = true } },
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Chogath_Mecha_Scream_SpeakersL_cas.troy", Flags = 0, EffectIDVar = "ScreamLeft", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, BoneName = "BUFFBONE_CSTM_SPEAKER_L", FacesTarget = true } },
      { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Owner", EffectName = "Chogath_Mecha_Scream_SpeakersR_cas.troy", Flags = 0, EffectIDVar = "ScreamRight", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Owner", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false, BoneName = "BUFFBONE_CSTM_SPEAKER_R", FacesTarget = true } },
    } },
  } },
}
