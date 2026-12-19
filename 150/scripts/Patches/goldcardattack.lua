-- NOT RETAIL. goldcardattack (1.0.0.132 script: the attack of Twisted Fate's Gold Card, Pick a Card) with the ward fix of the 1.0.0.150 notes
-- (V1.0.0.150: "Fixed: Pick a Card now damages wards properly."). The 132 TargetExecute gives any AI unit a basic attack of zero damage and
-- the card's magic damage as a spell hit; a ward's own script lets only a basic attack through (1 damage), so the card did nothing to a ward.
-- Reconstruction: a ward (the SharedWardBuff marker every ward carries, asked as SummonerTeleport asks it) is struck by the plain attack the
-- script already gives a unit that is not AI (base attack damage as a basic attack), which a ward takes; the card is spent as on any target.
-- The notes say only that the card damages wards; that the card's other effects are skipped on the ward itself is a choice.
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBIf", Where = { Src1Var = "Target", CompareOp = "CO_IS_TYPE_AI" },
    Before = {
      { Function = BBSetVarInTable, Params = { DestVar = "OnWard150", SrcValue = false } },
      { Function = BBIfHasBuff, Params = { OwnerVar = "Target", AttackerVar = "Nothing", BuffName = "SharedWardBuff" }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "OnWard150", SrcValue = true } },
      } },
      { Function = BBIf, Params = { Src1Var = "OnWard150", Value2 = true, CompareOp = CO_EQUAL }, SubBlocks = {
        { Function = BBGetStat, Params = { Stat = GetBaseAttackDamage, TargetVar = "Attacker", DestVar = "baseDamage" } },
        { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Target", Damage = 0, DamageVar = "baseDamage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_ATTACK, PercentOfAttack = 1, SpellDamageRatio = 0, PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
      } },
    },
    Block = { Function = BBElseIf, Params = { Src1Var = "Target", CompareOp = CO_IS_TYPE_AI } } },
}
