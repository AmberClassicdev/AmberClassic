-- NOT RETAIL. IreliaTranscendentBlades, Transcendent Blades (R) (1.0.0.132 script).
-- Riot's 1.0.0.150 server flings a blade with the first cast too: four casts per ult, each with its IreliaTranscendentBladesSpell missile
-- (replay 150 5f6e…, allied Irelia: 8 ults, 32 casts, 32 missiles; the Spell4 animation and the IreliaTranscendentBladesSpell add with 4 stacks
-- only on the first cast of each). At every cast, the first included, R's cooldown goes to 0 then 0.5 s (SetCooldown); the stack count falls
-- 3, 2, 1 with the first three blades and the buff is removed at the fourth, which ends the ult (irelia_ult_energy_ready.troy at that cast).
-- Three Irelia_ult_dagger_active_04.troy are drawn per ult (24 for 8 ults), not four. The 1.0.0.132 script flings blades only on recasts (five
-- casts per ult): the activation here runs the recast's firing blocks in place of its 0.25 s cooldown, counts 3 blades for the remaining
-- dagger effects (BuffOnSpellCast takes one per recast by the stack count: 3, 2, 1) and leaves out the fourth dagger (BUFFBONE_CSTM_DAGGER5,
-- the one no count removes). RiotZed's 4.17 server does the same (kit.irelia.r-first-blade-417: 18 ults, 66 blades, no DAGGER5 effect).
-- The cooldown set when the ult ends is R's 1.0.0.150 Cooldown (70/60/50 in IreliaTranscendentBlades.inibin; the replay's SetCooldown at the
-- last blade: 70 s five times at rank one, 60 s three times at rank two), read from the spell data in place of the script's 60/50/40.
-- R stays aimed at the ground (TargettingType 6 in the 1.0.0.150 record; 4, SelfAOE, in the 1.0.0.132 one). The script's OnBuffActivate set
-- TTYPE_Location and its OnBuffDeactivate TTYPE_SelfAOE, so from the second ult of a game the first press carried no aim and its blade left along
-- no chosen direction. Riot's server never sent a targeting change for her (0x17 type 0: none in one 1.0.0.150 and three 1.0.0.151 games), and
-- all 149 blades of those games, 38 of them the first of an ult, leave toward the cast's point.
Patches = {
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSetTargetingType", Blocks = {} },
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSetTargetingType", Blocks = {} },
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "NewCd" }, Block = {
      Function = BBGetSpellEffect, Params = { DestVar = "NewCd", DestVarTable = "NextBuffVars", DataField = "Cooldown", DataFieldByLevel = true } } },
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "Blades", SrcValue = 4 }, Set = { SrcValue = 3 } },
  { Global = "SelfExecuteBuildingBlocks", Function = "BBSetSlotSpellCooldownTime", Where = { SrcValue = 0.25 }, Blocks = {
      { Function = BBGetCastInfo, Params = { DestVar = "Level", Info = GetCastSpellLevelPlusOne } },
      { Function = BBGetCastSpellTargetPos, Params = { DestVar = "TargetPos" } },
      { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Nothing", PosVar = "TargetPos", EndPosVar = "TargetPos",
          SlotType = ExtraSlots, SlotNumber = 0, OverrideForceLevel = 0, OverrideForceLevelVar = "Level", OverrideCoolDownCheck = true,
          FireWithoutCasting = true, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false, UseAutoAttackSpell = false,
          OverrideCastPosition = false } },
      { Function = BBSetSlotSpellCooldownTime, Params = { OwnerVar = "Owner", SlotType = SpellSlots, SpellbookType = SPELLBOOK_CHAMPION,
          SpellSlotValue = 3, SrcValue = 0.5 } },
      { Function = BBSpellBuffRemove, Params = { AttackerVar = "Owner", TargetVar = "Owner", BuffName = "IreliaTranscendentBladesSpell" } },
    } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectIDVar = "Particle4", BoneName = "BUFFBONE_CSTM_DAGGER5" },
    Blocks = {} },
}
