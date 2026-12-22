-- Rengar, Bola Strike with five Ferocity: the bola reaching its target, and the root it leaves (see RengarE.lua). NOT RETAIL: written
-- The root is a BUFF_Net (22), as Riot's 1.0.0.151 server sent RengarEFinalMAX (33 of 33) and as Riot's own roots are typed.
-- for Amberline (150/scripts/README.md). In the 1.0.0.150 client this script is also the root buff (its stub carries BuffName RengarERoot,
-- the icon and the "Snared" text). 1.0.0.150 tooltip: "Ferocity bonus: Roots the target for Effect5 second". The damage and the slow
-- are RengarE's, as the tooltip gives them; this file's own Effect1/Effect3 (10 more) are not in any tooltip and are not used.
-- Wiki of October 2012: "The slow is applied in full after the 1 second, and decays over the remaining 1.5 seconds".
TargetExecuteBuildingBlocks = {
  { Function = BBGetSlotSpellInfo, Params = { DestVar = "Level", SpellSlotValue = 2, SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots,
      OwnerVar = "Attacker", Function = GetSlotSpellLevel } },
  { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "TeamID" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "RengarE", Effect = 1, LevelVar = "Level" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "RengarE", DataField = "Coefficient" } },
  { Function = BBGetStat, Params = { Stat = GetFlatPhysicalDamageMod, TargetVar = "Attacker", DestVar = "Total" } },
  { Function = BBMath, Params = { Src1Var = "Total", Src2Var = "Ratio", Src1Value = 0, Src2Value = 0, DestVar = "Bonus", MathOp = MO_MULTIPLY } },
  { Function = BBMath, Params = { Src1Var = "Damage", Src2Var = "Bonus", Src1Value = 0, Src2Value = 0, DestVar = "Damage", MathOp = MO_ADD } },
  { Function = BBBreakSpellShields, Params = { TargetVar = "Target" } },
  { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Target", Damage = 0,
      DamageVar = "Damage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELL, PercentOfAttack = 1, SpellDamageRatio = 0,
      PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Slow", SpellName = "RengarE", Effect = 3, LevelVar = "Level" } },
  { Function = BBMath, Params = { Src1Var = "Slow", Src1Value = 0, Src2Value = -0.01, DestVar = "Slow", DestVarTable = "NextBuffVars", MathOp = MO_MULTIPLY } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Root", SpellName = "RengarE", Effect = 5, LevelVar = "Level" } },
  { Function = BBSpellEffectCreate, Params = { BindObjectVar = "Target", EffectName = "RengarEMax_tar.troy", Flags = 0, EffectIDVar = "Snare", EffectIDVarTable = "NextBuffVars",
      TargetObjectVar = "Target", SpecificUnitOnlyVar = "Nothing", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false,
      FOWTeam = TEAM_UNKNOWN, FOWTeamOverrideVar = "TeamID", FOWVisibilityRadius = 10, SendIfOnScreenOrDiscard = true,
      FollowsGroundTilt = false, FacesTarget = false } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "RengarEFinalMAX", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Net, MaxStack = 1, NumberOfStacks = 1, Duration = 0, DurationVar = "Root",
      BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = true, IsHiddenOnClient = false } },
  { Function = BBMath, Params = { Src1Value = 2.5, Src2Var = "Root", Src2Value = 0, DestVar = "Duration", DestVarTable = "NextBuffVars", MathOp = MO_SUBTRACT } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Attacker", BuffName = "RengarESlow", BuffAddType = BUFF_REPLACE_EXISTING,
      StacksExclusive = true, BuffType = BUFF_Slow, MaxStack = 1, NumberOfStacks = 1, Duration = 2.5, BuffVarsTable = "NextBuffVars",
      TickRate = 0, CanMitigateDuration = true, IsHiddenOnClient = false } },
}
OnBuffActivateBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanMove } },
  { Function = BBApplyAssistMarker, Params = { Duration = 10, TargetVar = "Owner", SourceVar = "Attacker" } },
}
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = false, Status = SetCanMove } },
}
-- The snare's effect goes with the root: Riot's 1.0.0.150/151 server removed it every time (38 of 38, 1.1 to 1.2 s).
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Snare", EffectIDVarTable = "InstanceVars" } },
  { Function = BBSetStatus, Params = { TargetVar = "Owner", SrcValue = true, Status = SetCanMove } },
}
