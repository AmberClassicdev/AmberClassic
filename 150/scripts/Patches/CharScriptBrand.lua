-- NOT RETAIL. CharScriptBrand (1.0.0.132 script): the 1.0.0.150 stub also preloads BrandPassiveRunspeed and BrandZombieResurrection, the runs
-- and the return to life of Zombie Brand (Spells/BrandPassiveRunspeed.lua, Spells/BrandZombieResurrection.lua).
Patches = {
  { Global = "CharOnActivateBuildingBlocks", Append = {
    { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "BrandPassiveRunspeed", BuffAddType = BUFF_REPLACE_EXISTING,
        StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
  } },
  { Global = "CharOnResurrectBuildingBlocks", Append = {
    { Function = BBGetSkinID, Params = { UnitVar = "Owner", SkinIDVar = "BrandSkin" } },
    { Function = BBIf, Params = { Src1Var = "BrandSkin", Value2 = 4, CompareOp = CO_EQUAL }, SubBlocks = {
      { Function = BBSpellBuffAdd, Params = { TargetVar = "Owner", AttackerVar = "Owner", BuffName = "BrandZombieResurrection", BuffAddType = BUFF_REPLACE_EXISTING,
          StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 25000, BuffVarsTable = "NextBuffVars",
          TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = true } },
    } },
  } },
}
