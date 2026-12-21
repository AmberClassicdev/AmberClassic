-- NOT RETAIL. The second Vile Sting of Vilemaw's pair (1.0.0.150, the new Twisted Treeline): TT_ActionTimer / TT_ActionTimer2 cast Melee1
-- (TT_SpiderbossAttack2) and add this hidden buff; when it ends, 0.52 s later, Vilemaw casts Melee2 (TT_SpiderbossAttack3, Data*Spell2) at the
-- same champion. Riot's server cast the two 0.52 s apart both times (replay 1.0.0.151 0b45a6be: 20:12.882 / 20:13.403, 20:20.175 / 20:20.696).
-- No 1.0.0.150 file names this delay; the buff is ours (the stubs' TT_BossAttack2 preloads a TestCube and TT_SpiderbossAttackCaster, a
-- different thing). The champion comes in the buff's variables (InstanceVars.Victim).
NonDispellable = true
OnBuffDeactivateBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Victim", SrcVar = "Victim", SrcVarTable = "InstanceVars" } },
    { Function = BBIf, Params = { Src1Var = "Victim", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
      { Function = BBSpellCast, Params = { CasterVar = "Owner", TargetVar = "Victim", PosVar = "Owner", EndPosVar = "Owner", OverrideCastPosition = false,
        SlotNumber = 1, SlotType = SpellSlots, OverrideForceLevel = 1, OverrideCoolDownCheck = true, FireWithoutCasting = false,
        UseAutoAttackSpell = false, ForceCastingOrChannelling = false, UpdateAutoAttackTimer = false } },
    } },
  } },
}
