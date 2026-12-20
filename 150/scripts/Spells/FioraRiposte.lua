-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Riposte: for Effect2 (1.5) s Fiora parries the next basic attack an enemy champion or monster lands on her: it deals nothing and
-- FioraRiposteMissile (ExtraSpell4) strikes the attacker for Effect3 (60/110/160/210/260) + Coefficient (1.0) ability power magic
-- damage. The 150 tooltip: "Works against champions, monsters, and large minions" (siege and super minions, BBIsLargeMinion).
-- The 150 script also preloads fiora_parry_block_sound.troy, but the client has no such particle file: it is not created.
-- The parry shows game_lua_Riposte_Block ("Parried!" in the 150 fontconfig_en_US) over the attacker and over Fiora: the key is the 150
-- client's, that it is said over both is the RiotZed 4.17 kit's captured traffic. No clip is played: the records name Spell2 (Riposte)
-- and Spell3 (FioraRiposteMissile), and neither is in the 150 animation files of Fiora (Fiora.blnd, FioraSchoolTeacher.blnd).
-- Order: Riot's 1.0.0.151 parry frames (replay 787ad450, 3 parries) send FioraRiposteMissile (0x3A) first, then the two texts (0x18,
-- attacker then Fiora), then the removal of FioraRiposte (0x79), the block effect last (with the frame's other effects): the missile is
-- cast before the texts.
SelfExecuteBuildingBlocks = {
  { Function = BBGetSpellEffect, Params = { DestVar = "Duration", Effect = 2 } },
  { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "FioraRiposte", BuffAddType = BUFF_REPLACE_EXISTING, BuffType = BUFF_CombatEnchancer, Duration = 0, DurationVar = "Duration", MaxStack = 1, NumberOfStacks = 1, StacksExclusive = true, CanMitigateDuration = false, BuffVarsTable = "NextBuffVars", TickRate = 0 } },
}
BuffOnPreDamageBuildingBlocks = {
  { Function = BBIf, Params = { CompareOp = CO_DAMAGE_SOURCETYPE_IS, Value1 = DAMAGESOURCE_ATTACK }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Parry", SrcValue = false } },
    { Function = BBIf, Params = { Src1Var = "Attacker", CompareOp = CO_IS_TYPE_HERO }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Parry", SrcValue = true } },
    } },
    { Function = BBGetTeamID, Params = { TargetVar = "Attacker", DestVar = "AttackerTeam" } },
    { Function = BBIf, Params = { Src1Var = "AttackerTeam", Value2 = TEAM_NEUTRAL, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Parry", SrcValue = true } },
    } },
    { Function = BBIsLargeMinion, Params = { UnitVar = "Attacker", DestVar = "Large" } },
    { Function = BBIf, Params = { Src1Var = "Large", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVar = "Parry", SrcValue = true } },
    } },
    { Function = BBIf, Params = { Src1Var = "Parry", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Attacker", Src2Var = "Owner", CompareOp = CO_DIFFERENT_TEAM }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "DamageAmount", SrcValue = 0 } },
        { Function = BBGetSlotSpellInfo, Params = { Function = GetSlotSpellLevel, OwnerVar = "Owner", SpellbookType = SPELLBOOK_CHAMPION, SlotType = SpellSlots, SpellSlotValue = 1, DestVar = "Level" } },
        { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Attacker", PosVar = "Attacker", EndPosVar = "Attacker", OverrideCastPosition = false, SlotType = ExtraSlots, SlotNumber = 3, OverrideForceLevel = 0, OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true, FireWithoutCasting = true, UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
        { Function = BBSay, Params = { OwnerVar = "Attacker", ToSay = "game_lua_Riposte_Block" } },
        { Function = BBSay, Params = { OwnerVar = "Owner", ToSay = "game_lua_Riposte_Block" } },
        { Function = BBSpellEffectCreate, Params = { EffectName = "fiora_parry_block.troy", BindObjectVar = "Owner", TargetObjectVar = "Owner", BoneName = "", Flags = 0, FOWTeam = TEAM_UNKNOWN, SpecificTeamOnly = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = true, FollowsGroundTilt = false, FacesTarget = false, UseSpecificUnit = false, SpecificUnitOnlyVar = "Owner" } },
        { Function = BBSpellBuffRemoveCurrent, Params = { TargetVar = "Owner" } },
      } },
    } },
  } },
}
