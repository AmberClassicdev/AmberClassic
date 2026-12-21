-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only). The descriptions follow the English tooltips of the 150 client era (fontconfig_en_US 0.0.0.112).
-- A spiderling's rules (BUFF_Internal on the spiderling, never sent; Elise is its caster). Riot's 1.0.0.150 server sent no buff on a
-- spiderling but its fades and EliseSpiderWSpiderling (replays of 150/replays), so the rules sit under this name of the 150 client's list.
-- It has Effect1 (10/20/30/40) + Coefficient2 (0.1) of Elise's ability power as attack damage (physical: the 150 tooltip does not name
-- the type), Skittering Frenzy's Effect5 (5-25)% attack speed once Elise has a rank in it (the active part is EliseSpiderWSpiderling), and
-- takes Effect4 (10-40)% less from area spells (DAMAGESOURCE_SPELLAOE). Health: 100 + 25 per level of Elise's, summoned at full.
-- Its hit draws Elise_spiderling_basicattack_tar.troy on the target's C_BUFFBONE_GLB_CHEST_LOC (Elise_spiderling_basicattack_tar_W.troy
-- during the frenzy), and while Elise's EliseSpiderW lasts heals her with Elise_human_W_heal_buff.troy (Riot's traffic: both in one
-- group at each spiderling hit). Which of the two buffs picks the _W effect is not known: the spiderling's own is taken.
-- It goes with Elise (at once: Riot's spiderlings died in the tick of her death) or when she leaves Spider Form (EliseSpiderlingFadeOut:
-- faded, dead 1 s later). Killed, it takes one off EliseSpiderlingsReady, as Riot's count went down with a spiderling's death.
BuffOnUpdateStatsBuildingBlocks = {
  { Function = BBSetBuffCasterUnit, Params = { CasterVar = "Elise" } },
  -- Health 125 at Elise's level 1 to 550 at 18: the record's 100 plus 25 per level of hers (V3.10 notes: "Spiderling health reduced to
  -- 90 - 260 from 125 - 550"). Riot's 1.0.0.150 spiderlings took up to 444 damage before dying 20 min into a game (replay 97b41d48).
  { Function = BBGetLevel, Params = { TargetVar = "Elise", DestVar = "EliseLevel" } },
  { Function = BBMath, Params = { Src1Var = "EliseLevel", Src1Value = 0, Src2Value = 25, MathOp = MO_MULTIPLY, DestVar = "ExtraHealth" } },
  { Function = BBIncStat, Params = { Stat = IncFlatHPPoolMod, TargetVar = "Owner", Delta = 0, DeltaVar = "ExtraHealth" } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Elise", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "RLevel" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", Effect = 1, SpellName = "EliseR", LevelVar = "RLevel" } },
  { Function = BBGetSpellCoefficient, Params = { DestVar = "Ratio", Coefficient = 2, SpellName = "EliseR" } },
  { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Elise", DestVar = "AbilityPower" } },
  { Function = BBMath, Params = { Src1Var = "AbilityPower", Src1Value = 0, Src2Var = "Ratio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Extra" } },
  { Function = BBMath, Params = { Src1Var = "Damage", Src1Value = 0, Src2Var = "Extra", Src2Value = 0, MathOp = MO_ADD, DestVar = "Damage" } },
  { Function = BBIncStat, Params = { Stat = IncFlatPhysicalDamageMod, TargetVar = "Owner", Delta = 0, DeltaVar = "Damage" } },
  { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Elise", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 1, DestVar = "WLevel" } },
  { Function = BBIf, Params = { Src1Var = "WLevel", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
    { Function = BBGetSpellEffect, Params = { DestVar = "Haste", Effect = 5, SpellName = "EliseSpiderW", LevelVar = "WLevel" } },
    { Function = BBMath, Params = { Src1Var = "Haste", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVar = "Haste" } },
    { Function = BBIncStat, Params = { Stat = IncPercentAttackSpeedMod, TargetVar = "Owner", Delta = 0, DeltaVar = "Haste" } },
  } },
}
BuffOnPreDamageBuildingBlocks = {
  { Function = BBIf, Params = { CompareOp = CO_DAMAGE_SOURCETYPE_IS, Value1 = DAMAGESOURCE_SPELLAOE }, SubBlocks = {
    { Function = BBSetBuffCasterUnit, Params = { CasterVar = "Elise" } },
    { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Elise", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 3, DestVar = "RLevel" } },
    { Function = BBGetSpellEffect, Params = { DestVar = "Reduction", Effect = 4, SpellName = "EliseR", LevelVar = "RLevel" } },
    { Function = BBMath, Params = { Src1Value = 100, Src2Var = "Reduction", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Kept" } },
    { Function = BBMath, Params = { Src1Var = "Kept", Src1Value = 0, Src2Value = 100, MathOp = MO_DIVIDE, DestVar = "Kept" } },
    { Function = BBMath, Params = { Src1Var = "DamageAmount", Src1Value = 0, Src2Var = "Kept", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "DamageAmount" } },
  } },
}
BuffOnHitUnitBuildingBlocks = {
  { Function = BBSetBuffCasterUnit, Params = { CasterVar = "Elise" } },
  { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Miss, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", BuffName = "EliseSpiderWSpiderling" }, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_spiderling_basicattack_tar_W.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "C_BUFFBONE_GLB_CHEST_LOC", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_spiderling_basicattack_tar.troy", BindObjectVar = "Target", TargetObjectVar = "Target", BoneName = "C_BUFFBONE_GLB_CHEST_LOC", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
    } },
    { Function = BBIf, Params = { Src1Var = "Elise", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
      { Function = BBIfHasBuff, Params = { OwnerVar = "Elise", BuffName = "EliseSpiderW" }, SubBlocks = {
        { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Elise", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 1, DestVar = "WLevel" } },
        { Function = BBGetSpellEffect, Params = { DestVar = "Heal", Effect = 1, SpellName = "EliseSpiderW", LevelVar = "WLevel" } },
        { Function = BBGetSpellCoefficient, Params = { DestVar = "HealRatio", Coefficient = 1, SpellName = "EliseSpiderW" } },
        { Function = BBGetStat, Params = { Stat = GetFlatMagicDamageMod, TargetVar = "Elise", DestVar = "HealAP" } },
        { Function = BBMath, Params = { Src1Var = "HealAP", Src1Value = 0, Src2Var = "HealRatio", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "HealBonus" } },
        { Function = BBMath, Params = { Src1Var = "Heal", Src1Value = 0, Src2Var = "HealBonus", Src2Value = 0, MathOp = MO_ADD, DestVar = "Heal" } },
        { Function = BBIncHealth, Params = { TargetVar = "Elise", HealerVar = "Elise", Delta = 0, DeltaVar = "Heal" } },
        { Function = BBSpellEffectRemove, Params = { EffectIDVar = "HealFx", EffectIDVarTable = "CharVars" } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "Elise_human_W_heal_buff.troy", BindObjectVar = "Elise", TargetObjectVar = "Elise", BoneName = "C_BUFFBONE_GLB_CENTER_LOC", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner", EffectIDVar = "HealFx", EffectIDVarTable = "CharVars" } },
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Elise", AttackerVar = "Elise", BuffName = "EliseHumanEHeal", IsHiddenOnClient = true, BuffAddType = BUFF_RENEW_EXISTING, BuffType = BUFF_Haste, Duration = 1, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
      } },
    } },
  } },
}
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBSetBuffCasterUnit, Params = { CasterVar = "Elise" } },
  { Function = BBIf, Params = { Src1Var = "Elise", CompareOp = CO_IS_DEAD }, SubBlocks = {
    { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBIfHasBuff, Params = { OwnerVar = "Elise", BuffName = "EliseR" }, SubBlocks = {
      
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", BuffName = "EliseSpiderlingFadeOut2" }, SubBlocks = {
        
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Elise", BuffName = "EliseSpiderlingFadeOut", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_Aura, Duration = 100, MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
      } },
    } },
  } },
}
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSetBuffCasterUnit, Params = { CasterVar = "Elise" } },
  { Function = BBSpellBuffRemoveStacks, Params = { TargetVar = "Elise", AttackerVar = "Owner", BuffName = "EliseSpiderling", NumStacks = 1 } },
  { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_DEAD }, SubBlocks = {
    { Function = BBSpellBuffRemoveStacks, Params = { TargetVar = "Elise", AttackerVar = "Elise", BuffName = "EliseSpiderlingsReady", NumStacks = 1 } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBApplyDamage, Params = { TargetVar = "Owner", AttackerVar = "Owner", CallForHelpAttackerVar = "Owner", Damage = 10000, DamageType = TRUE_DAMAGE, SourceDamageType = DAMAGESOURCE_INTERNALRAW, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  } },
}
