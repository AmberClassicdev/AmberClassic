-- NOT RETAIL. GarenSlash2, Decisive Strike's hit (1.0.0.132 script) with the 1.0.0.145 change "Can now critically strike again" (patch notes
-- 1.0.0.145, riftpatchnotes.com). The 132 script sets HitResult false and passes IgnoreDamageCrit; the patch rolls the crit chance as the shipped
-- Parley does (HIT_Critical or HIT_Normal) and lets the damage calls use it. Damage and silence by rank are BbScriptOverridesLine rows.
-- The strike also ends the armed buff GarenSlash3, which the 132 script removes when the swing starts (see GarenSlash3.lua here).
Patches = {
  { Global = "TargetExecuteBuildingBlocks", Function = "BBGetTotalAttackDamage",
    Before = { { Function = BBSpellBuffRemove, Params = { BuffName = "GarenSlash3", AttackerVar = "Owner", TargetVar = "Owner", ResetDuration = 0 } } } },
  { Global = "TargetExecuteBuildingBlocks", Function = "BBSetVarInTable", Where = { DestVar = "HitResult" },
    Blocks = {
      { Function = BBGetStat, Params = { Stat = GetFlatCritChanceMod, TargetVar = "Attacker", DestVar = "CritChance" } },
      { Function = BBIf, Params = { Src1Var = "CritChance", CompareOp = CO_RANDOM_CHANCE_LESS_THAN },
        SubBlocks = { { Function = BBSetVarInTable, Params = { DestVar = "HitResult", SrcValue = HIT_Critical } } } },
      { Function = BBElse, Params = {}, SubBlocks = { { Function = BBSetVarInTable, Params = { DestVar = "HitResult", SrcValue = HIT_Normal } } } },
    } },
  { Global = "TargetExecuteBuildingBlocks", Function = "BBApplyDamage", Where = { DamageVar = "DealtDamage" }, Set = { IgnoreDamageCrit = false }, Count = 2 },
}
