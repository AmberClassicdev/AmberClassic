-- NOT RETAIL. OlafRagnarok, Olaf's Ragnarok (1.0.0.132 script) with the 1.0.0.135 change (Olaf's patch history on the League of Legends wiki):
-- "Now grants 30 / 45 / 60 armor and magic resist instead of 20 / 30 / 40 flat damage reduction." The 150 data (Effect1 30 / 45 / 60) and the
-- 150 tooltip ("+@Effect1Amount@ Armor and Magic Resist") say the same. The buff's flat reduction of each hit (BuffOnPreDamage) is taken out
-- and the buff adds the rank's figure (the 132 variable DamageAbsorption, loaded with 30 / 45 / 60 by a BbScriptOverridesLine row) to Olaf's
-- armor and magic resist while it lasts.
Patches = {
  { Global = "BuffOnPreDamageBuildingBlocks", Function = "BBIf", Where = { Src1Var = "DamageType", Value2 = "TRUE_DAMAGE" }, Blocks = {} },
  { Global = "BuffOnUpdateStatsBuildingBlocks", Append = {
      { Function = BBIncStat, Params = { Stat = IncFlatArmorMod, TargetVar = "Owner", Delta = 0, DeltaVar = "DamageAbsorption", DeltaVarTable = "InstanceVars" } },
      { Function = BBIncStat, Params = { Stat = IncFlatSpellBlockMod, TargetVar = "Owner", Delta = 0, DeltaVar = "DamageAbsorption", DeltaVarTable = "InstanceVars" } },
    } },
}
