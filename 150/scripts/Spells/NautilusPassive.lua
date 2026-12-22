-- Nautilus, Staggering Blow (see CharScriptNautilus.lua). NOT RETAIL: written for Amberline.
-- NautilusPassiveRoot is a BUFF_Net (22), as Riot's 1.0.0.151 server sent it (58 of 58) and as Riot's own roots are typed.
-- The blow deals 2 + 6 x Nautilus's level bonus physical damage and roots for 0.5 / 0.75 / 1 s from levels 1 / 7 / 13 (LoL Wikia,
-- Nautilus, rev 1443242 of 2012-11-02, text unchanged since rev 607995 of 2012-02-15; the 1.0.0.150 tooltip has the damage, @f1@, and the
-- root, @f2@; V3.14 patch notes give the same earlier root). Towers are not rooted. Once per target every 9.75 s: the tooltip says 12, but
-- Riot's 1.0.0.151 and 152 servers showed NautilusPassiveCheck (type 2, "Grounded") for 9.75 s on 186 of 186 staggers and staggered the same
-- target again from 10.6 s on. No 1.0.0.150 replay has Nautilus; the notes of 1.0.0.135 to 152 never mention the passive, so 9.75 s is
-- inferred to hold for 1.0.0.150 too, against the tooltip.
-- The attack itself is one of the three attack spells of the 150 character record, each with its own clip: NautilusRavageStrikeAttack
-- (ExtraSpell2, Attack1) for a blow that will stagger, and under Titan's Wrath NautilusWideswingAttack (ExtraSpell6, Attack2) then
-- NautilusBackswingAttack (ExtraSpell5, Attack_back) in turn; their 150 stubs preload the passive's and the wrath's effects and buffs.
-- The order of the two wrath swings is a choice (the wide swing's stub preloads a NautilusBackswing mark, read here as "the back swing
-- comes next"). Nautilus_passive_impact.troy is the stagger's impact (preloaded by the 150 stub of NautilusRavageStrikeAttack).
-- Skins: the 1.0.0.150 stub preloads a variant of these effects per skin; the server picks it by BBGetSkinID (index of the character file:
-- 1 nautilus_Submarine = _submarine, 2 nautilus_Subterranean = _terranian, 3 nautilus_astronaut = _Astro). A skin without a variant keeps the base name.
BuffOnPreAttackBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Slot", SrcValue = -1 } },
  { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_AI }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
      { Function = BBIfNotHasBuff, Params = { OwnerVar = "Target", CasterVar = "Owner", BuffName = "NautilusPassiveCheck" }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "Slot", SrcValue = 1 } },
      } },
      { Function = BBElse, Params = {}, SubBlocks = {
        { Function = BBIfHasBuff, Params = { OwnerVar = "Owner", AttackerVar = "Owner", BuffName = "NautilusPiercingGazeShield" }, SubBlocks = {
          { Function = BBIf, Params = { Src1Var = "BackSwing", Src1VarTable = "CharVars", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
            { Function = BBSetVarInTable, Params = { DestVar = "Slot", SrcValue = 4 } },
            { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "BackSwing", SrcValue = false } },
          } },
          { Function = BBElse, Params = {}, SubBlocks = {
            { Function = BBSetVarInTable, Params = { DestVar = "Slot", SrcValue = 5 } },
            { Function = BBSetVarInTable, Params = { DestVarTable = "CharVars", DestVar = "BackSwing", SrcValue = true } },
          } },
        } },
      } },
    } },
  } },
  { Function = BBIf, Params = { Src1Var = "Slot", Value2 = 0, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBOverrideAutoAttack, Params = { OwnerVar = "Owner", SlotType = ExtraSlots, SpellSlot = 0, SpellSlotVar = "Slot", CancelAttack = false, AutoAttackSpellLevel = 1 } },
    -- Riot's 1.0.0.151 and 152 servers named the base attack (0x0C/0x1A slot byte 0x40) for each of these swings, and drew between the two
    -- attacks of the record only for the others.
    { Function = BBSetAttackSlots150, Params = { TargetVar = "Owner", Slot1 = 0 } },
  } },
  { Function = BBElse, Params = {}, SubBlocks = {
    { Function = BBRemoveOverrideAutoAttack, Params = { OwnerVar = "Owner", CancelAttack = false } },
    { Function = BBSetAttackSlots150, Params = { TargetVar = "Owner", Clear = true } },
  } },
}
BuffOnHitUnitBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Miss, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "HitResult", Value2 = HIT_Dodge, CompareOp = CO_NOT_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
        { Function = BBIfNotHasBuff, Params = { OwnerVar = "Target", CasterVar = "Owner", BuffName = "NautilusPassiveCheck" }, SubBlocks = {
          { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "HeroLevel" } },
          { Function = BBSetVarInTable, Params = { DestVar = "Root", SrcValue = 0.5 } },
          { Function = BBIf, Params = { Src1Var = "HeroLevel", Value2 = 7, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
            { Function = BBSetVarInTable, Params = { DestVar = "Root", SrcValue = 0.75 } },
          } },
          { Function = BBIf, Params = { Src1Var = "HeroLevel", Value2 = 13, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
            { Function = BBSetVarInTable, Params = { DestVar = "Root", SrcValue = 1 } },
          } },
          { Function = BBMath, Params = { Src1Var = "HeroLevel", Src1Value = 0, Src2Value = 6, DestVar = "Bonus", MathOp = MO_MULTIPLY } },
          { Function = BBMath, Params = { Src1Var = "Bonus", Src1Value = 0, Src2Value = 2, DestVar = "Bonus", MathOp = MO_ADD } },
          -- Riot's 1.0.0.151 server sends Staggering Blow's hit as one basic-attack damage packet (111 attacks read, no second
          -- physical packet): the bonus is part of the attack's own damage.
          { Function = BBMath, Params = { Src1Var = "DamageAmount", Src2Var = "Bonus", Src1Value = 0, Src2Value = 0, DestVar = "DamageAmount", MathOp = MO_ADD } },
          { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "At" } },
          { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "NautilusSkin" } },
          { Function = BBIf, Params = { Src1Var = "NautilusSkin", Value2 = 3, CompareOp = CO_EQUAL }, SubBlocks = {
            { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_Astro_passive_impact.troy", BindObjectVar = "Nothing", PosVar = "At", TargetObjectVar = "Target", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
          } },
          { Function = BBElse, Params = {}, SubBlocks = {
            { Function = BBSpellEffectCreate, Params = { EffectName = "Nautilus_passive_impact.troy", BindObjectVar = "Nothing", PosVar = "At", TargetObjectVar = "Target", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
          } },
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "NautilusPassiveRoot",
              BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Net, MaxStack = 1, NumberOfStacks = 1,
              Duration = 0, DurationVar = "Root", BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = true,
              IsHiddenOnClient = false } },
          { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "NautilusPassiveCheck",
              BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_CombatEnchancer, MaxStack = 1, NumberOfStacks = 1,
              Duration = 9.75, BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false } },
        } },
      } },
    } },
  } },
}
-- Staggering Blow's tooltip (Riot's replays, Nautilus's buff slot 1: 8, 14, 20 ... then 0.5 s, 0.75 s from level 7): @f1@ = 2 + 6 x level, @f2@ = the root.
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "TipLevel" } },
  { Function = BBMath, Params = { Src1Var = "TipLevel", Src1Value = 0, Src2Value = 6, MathOp = MO_MULTIPLY, DestVar = "TipDamage" } },
  { Function = BBMath, Params = { Src1Var = "TipDamage", Src1Value = 0, Src2Value = 2, MathOp = MO_ADD, DestVar = "TipDamage" } },
  { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "TipDamage", Index = 1 } },
  { Function = BBSetVarInTable, Params = { DestVar = "TipRoot", SrcValue = 0.5 } },
  { Function = BBIf, Params = { Src1Var = "TipLevel", Value2 = 7, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "TipRoot", SrcValue = 0.75 } },
  } },
  { Function = BBIf, Params = { Src1Var = "TipLevel", Value2 = 13, CompareOp = CO_GREATER_THAN_OR_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "TipRoot", SrcValue = 1 } },
  } },
  { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "TipRoot", Index = 2 } },
}
