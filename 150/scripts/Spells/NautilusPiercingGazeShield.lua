-- Nautilus, Titan's Wrath: the shield and the burning attacks (see NautilusPiercingGaze.lua). NOT RETAIL: written for Amberline.
-- The shield follows the shipped BlindMonkWOneShield.
-- Its end: Riot's 1.0.0.151 and 152 servers showed SpellEffect_proc on Nautilus each time damage used the shield up (48 of 48) and nothing when it ran
-- out (0 of 36). Nautilus_W_shield_deactive, which the 150 stub preloads too, never came in those 84 ends; ours drew it at every end.
-- Skins: the 1.0.0.150 stub preloads a variant of these effects per skin; the server picks it by BBGetSkinID (index of the character file:
-- 1 nautilus_Submarine = _submarine, 2 nautilus_Subterranean = _terranian, 3 nautilus_astronaut = _Astro). A skin without a variant keeps the base name.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "ShieldAbsorb", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "ShieldAbsorb", ValueVarTable = "InstanceVars", Index = 1 } },
  { Function = BBIncreaseShield, Params = { UnitVar = "Owner", AmountVar = "ShieldAbsorb", AmountVarTable = "InstanceVars", Amount = 0,
      MagicShield = true, PhysicalShield = true } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBRemoveOverrideAutoAttack, Params = { OwnerVar = "Owner", CancelAttack = false } },
  { Function = BBIf, Params = { Src1Var = "ShieldAbsorb", Src1VarTable = "InstanceVars", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBRemoveShield, Params = { UnitVar = "Owner", AmountVar = "ShieldAbsorb", AmountVarTable = "InstanceVars", Amount = 0,
        MagicShield = true, PhysicalShield = true } },
  } },
}
BuffOnPreDamageBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "OldShield", DestVarTable = "InstanceVars", SrcVar = "ShieldAbsorb", SrcVarTable = "InstanceVars" } },
  { Function = BBIf, Params = { Src1Var = "ShieldAbsorb", Src1VarTable = "InstanceVars", Src2Var = "DamageAmount", CompareOp = CO_GREATER_THAN_OR_EQUAL },
    SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "ShieldAbsorb", Src1VarTable = "InstanceVars", Src2Var = "DamageAmount", Src1Value = 0, Src2Value = 0,
        DestVar = "ShieldAbsorb", DestVarTable = "InstanceVars", MathOp = MO_SUBTRACT } },
    { Function = BBSetVarInTable, Params = { DestVar = "DamageAmount", SrcValue = 0 } },
    { Function = BBMath, Params = { Src1Var = "OldShield", Src1VarTable = "InstanceVars", Src2Var = "ShieldAbsorb", Src2VarTable = "InstanceVars",
        Src1Value = 0, Src2Value = 0, DestVar = "OldShield", DestVarTable = "InstanceVars", MathOp = MO_SUBTRACT } },
    { Function = BBReduceShield, Params = { UnitVar = "Owner", AmountVar = "OldShield", AmountVarTable = "InstanceVars", Amount = 0,
        MagicShield = true, PhysicalShield = true } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "DamageAmount", Src2Var = "ShieldAbsorb", Src2VarTable = "InstanceVars", Src1Value = 0, Src2Value = 0,
        DestVar = "DamageAmount", MathOp = MO_SUBTRACT } },
    { Function = BBSetVarInTable, Params = { DestVar = "ShieldAbsorb", DestVarTable = "InstanceVars", SrcValue = 0 } },
    { Function = BBReduceShield, Params = { UnitVar = "Owner", AmountVar = "OldShield", AmountVarTable = "InstanceVars", Amount = 0,
        MagicShield = true, PhysicalShield = true } },
    { Function = BBSpellEffectCreate, Params = { EffectName = "SpellEffect_proc.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
  } },
}
BuffOnHitUnitBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Miss, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Dodge, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Level", DestVarTable = "NextBuffVars", SrcVar = "Level", SrcVarTable = "InstanceVars" } },
      { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
        { Function = BBGetSpellEffect, Params = { DestVar = "Splash", SpellName = "NautilusPiercingGaze", DataField = "CastRadius" } },
        { Function = BBGetSpellEffect, Params = { DestVar = "Half", SpellName = "NautilusPiercingGaze", Effect = 4, LevelVar = "Level", LevelVarTable = "InstanceVars" } },
        { Function = BBMath, Params = { Src1Var = "Half", Src1Value = 0, Src2Value = 0.5, DestVar = "Half", MathOp = MO_MULTIPLY } },
        { Function = BBGetSpellEffect, Params = { DestVar = "HalfRatio", SpellName = "NautilusPiercingGaze", DataField = "Coefficient" } },
        { Function = BBMath, Params = { Src1Var = "HalfRatio", Src1Value = 0, Src2Value = 0.5, DestVar = "HalfRatio", MathOp = MO_MULTIPLY } },
        { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "At" } },
        { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "NautilusSkin" } },
        { Function = BBIf, Params = { Src1Var = "NautilusSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_Astro_W_aoe_dot_impact.troy", BindObjectVar = "Nothing", PosVar = "At", TargetObjectVar = "Target", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
        } },
        { Function = BBElse, Params = {}, SubBlocks = {
          { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_W_aoe_dot_impact.troy", BindObjectVar = "Nothing", PosVar = "At", TargetObjectVar = "Target", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
        } },
        { Function = BBForEachUnitInTargetArea, Params = { AttackerVar = "Owner", CenterVar = "Target", Range = 0, RangeVar = "Splash",
            Flags = "AffectEnemies AffectNeutral AffectMinions AffectHeroes ", IteratorVar = "Unit", InclusiveBuffFilter = true }, SubBlocks = {
          -- Riot 1.0.0.151 replays (no Titan's Wrath change in the 151 notes): each hit deals one magic damage packet at once to every
          -- unit of the splash and a second, equal one about 1 s later (17 of 17 single hits); the buff is sent with 1.5 s (26 of 26)
          -- and a new hit on a burning unit deals its damage without a new BuffAdd. So: half now, half from the buff's tick at 1 s.
          { Function = BBApplyDamage, Params = { AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", TargetVar = "Unit", Damage = 0,
              DamageVar = "Half", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLPERSIST,
              PercentOfAttack = 1, SpellDamageRatio = 0, SpellDamageRatioVar = "HalfRatio",
              PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Unit", AttackerVar = "Owner", BuffName = "NautilusWDoT",
              BuffAddType = BUFF_RENEW_EXISTING, StacksExclusive = true, BuffType = BUFF_Damage, MaxStack = 1, NumberOfStacks = 1,
              Duration = 1.5, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
        } },
      } },
    } },
  } },
}
