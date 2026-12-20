-- NOT RETAIL. Crescendo, 1.0.0.150. Written for 150 in place of the 1.0.0.132 file, which it follows (each champion the chord reaches dances,
-- stunned, for 1.5 s: the 150 tooltip "forcing enemy Champions to dance for 1.5 seconds"), with the 1.0.0.143 change "Damage changed to instant
-- from over time" (Sona's patch history on the League of Legends wiki): the whole Effect1 (+ Coefficient x ability power) magic damage lands when
-- the chord hits, instead of in three steps over the stun. Being instant, it is no longer lost when the stun is cleansed (same notes).
-- SonaCrescendo_buf.troy: the 132 template's AutoBuffActivateEffect, gone from the 150 template (which keeps only Stun_glb on the head) and
-- preloaded by the 150 stub; Riot's 1.0.0.151 traffic sends it as a server effect bound to the stunned champion (target 0), so the buff makes it.
OnBuffActivateBuildingBlocks = {
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = false, Status = SetCanCast}},
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = false, Status = SetCanAttack}},
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = false, Status = SetCanMove}},
  {Function = BBApplyAssistMarker, Params = {Duration = 10, TargetVar = "Owner", SourceVar = "Attacker"}},
  {Function = BBOverrideAnimation, Params = {ToOverrideAnim = "Idle1", OverrideAnim = "Dance", OwnerVar = "Owner"}},
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Owner", EffectName = "SonaCrescendo_buf.troy", Flags = 0, EffectIDVar = "CrescendoFx", EffectIDVarTable = "InstanceVars", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
}
OnBuffDeactivateBuildingBlocks = {
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = true, Status = SetCanCast}},
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = true, Status = SetCanAttack}},
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = true, Status = SetCanMove}},
  {Function = BBClearOverrideAnimation, Params = {ToOverrideAnim = "Idle1", OwnerVar = "Owner"}},
  {Function = BBSpellEffectRemove, Params = {EffectIDVar = "CrescendoFx", EffectIDVarTable = "InstanceVars"}},
}
BuffOnUpdateStatsBuildingBlocks = {
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = false, Status = SetCanAttack}},
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = false, Status = SetCanCast}},
  {Function = BBSetStatus, Params = {TargetVar = "Owner", SrcValue = false, Status = SetCanMove}},
}
TargetExecuteBuildingBlocks = {
  {Function = BBBreakSpellShields, Params = {TargetVar = "Target"}},
  {Function = BBGetSpellEffect, Params = {DestVar = "Damage", Effect = 1}},
  {Function = BBGetSpellCoefficient, Params = {DestVar = "Ratio", Coefficient = 1}},
  {Function = BBApplyDamage, Params = {AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Target", Damage = 0,
    DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
    SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Target", AttackerVar = "Attacker", BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true,
    BuffType = BUFF_Stun, MaxStack = 1, NumberOfStacks = 1, Duration = 1.5, BuffVarsTable = "NextBuffVars", TickRate = 0,
    CanMitigateDuration = false, IsHiddenOnClient = false}},
}
