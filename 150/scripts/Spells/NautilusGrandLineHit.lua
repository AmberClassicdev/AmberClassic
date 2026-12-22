-- Nautilus, Depth Charge: an enemy the charge runs over (see NautilusGrandLineTracker.lua). NOT RETAIL: written for Amberline.
-- Hidden mark, one per unit and cast (the 150 stub of NautilusGrandLine preloads this name): Effect1 + Coefficient * AP magic damage and
-- NautilusMinorKnockUp for 0.5 s (release text of 1.0.0.150), turrets excepted. Away = 1: around the target when the charge erupts, where Riot's
-- server adds NautilusKnockAway for 0.5 s in its place (5 of 5 in the 1.0.0.151 and 152 replays), away from Center, the target's place.
OnBuffActivateBuildingBlocks = {
  { Function = BBRequireVar, Params = { RequiredVar = "Level", RequiredVarTable = "InstanceVars" } },
  { Function = BBSetVarInTable, Params = { DestVar = "Level", SrcVar = "Level", SrcVarTable = "InstanceVars" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Damage", SpellName = "NautilusGrandLine", Effect = 1, LevelVar = "Level" } },
  { Function = BBGetSpellEffect, Params = { DestVar = "Ratio", SpellName = "NautilusGrandLine", DataField = "Coefficient" } },
  { Function = BBBreakSpellShields, Params = { TargetVar = "Owner" } },
  { Function = BBApplyDamage, Params = { AttackerVar = "Attacker", CallForHelpAttackerVar = "Attacker", TargetVar = "Owner", Damage = 0,
      DamageVar = "Damage", DamageType = MAGIC_DAMAGE, SourceDamageType = DAMAGESOURCE_SPELLAOE, PercentOfAttack = 1, SpellDamageRatio = 0,
      SpellDamageRatioVar = "Ratio", PhysicalDamageRatio = 1, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false } },
  { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Away", Src1VarTable = "InstanceVars", Value2 = 1, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSetVarInTable, Params = { DestVarTable = "NextBuffVars", DestVar = "Center", SrcVar = "Center", SrcVarTable = "InstanceVars" } },
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Attacker", BuffName = "NautilusKnockAway",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Stun, MaxStack = 1, NumberOfStacks = 1, Duration = 0.5,
          BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = true, IsHiddenOnClient = false } },
    } },
    { Function = BBElse, Params = {}, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Attacker", BuffName = "NautilusMinorKnockUp",
          BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Stun, MaxStack = 1, NumberOfStacks = 1, Duration = 0.5,
          BuffVarsTable = "NextBuffVars", TickRate = 0, CanMitigateDuration = true, IsHiddenOnClient = false } },
    } },
  } },
}
