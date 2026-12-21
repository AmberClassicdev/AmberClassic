-- NOT RETAIL: written by hand for 1.0.0.150. Hidden timer that ends gragas_bodySlam_cas.troy (made by HecarimUlt) when the charge ends, as Riot's
-- server killed it. The client builds no buff from a name it has no script for, so this one only runs here.
OnBuffDeactivateBuildingBlocks = {
  { Function = BBSpellEffectRemove, Params = { EffectIDVar = "Fx", EffectIDVarTable = "InstanceVars" } },
}
