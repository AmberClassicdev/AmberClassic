-- NOT RETAIL. Shadow Walk's "!", 1.0.0.150: on Evelynn while an enemy champion near her sees her, added and renewed by EvelynnWarning
-- (0.3 s, past one 0.25 s update: the duration of 115 of Riot's 129 adds). Riot's 151 servers sent it as a buff on her (129 BuffAdd2) with type 3 (CombatDehancer) and the hidden byte set: same here. evelynn-yikes.troy (yikes_exclamation, preloaded by the 150 file) is drawn over her for her own team:
-- "An exclamation symbol will appear over Evelynn, that is viewable by Evelynn and her allies" (the Evelynn page of the wiki, 11 November 2012).
OnBuffActivateBuildingBlocks = {
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "evelynn-yikes.troy", Flags = 0, BoneName = "head", EffectIDVar = "Yikes",
    EffectIDVarTable = "InstanceVars", TargetObjectVar = "Owner", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_OWNER,
    UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "Yikes", EffectIDVarTable = "InstanceVars"}},
}
