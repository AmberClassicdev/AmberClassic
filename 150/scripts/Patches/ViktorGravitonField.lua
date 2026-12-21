-- NOT RETAIL. ViktorGravitonField (1.0.0.132 script: Viktor's W) with the 1.0.0.133 change "Activation time reduced to 0.25 seconds from 0.5"
-- (Viktor's patch history on the League of Legends wiki, V1.0.0.133; the wiki's October 2012 page lists "Activation Time 0.25"). In the 132
-- script the field first acts on its first 0.5 s tick (BBExecutePeriodically, not immediately); the field's clock now starts 0.25 s back, so the
-- first slow lands 0.25 s after the cast and the stacks still come every 0.5 s. Reading "activation" as that first tick is this file's choice.
-- 1.0.0.136, same page: "Fixed a bug where it disappeared when Viktor died": the field's buff on Viktor now persists through death.
Patches = {
  { Global = "PersistsThroughDeath", Value = true, New = true },
  { Global = "OnBuffActivateBuildingBlocks", Append = {
    { Function = BBGetGameTime, Params = { SecondsVar = "Now" } },
    { Function = BBMath, Params = { Src1Var = "Now", Src1Value = 0, Src2Value = 0.25, DestVar = "DamageManaTimer", DestVarTable = "InstanceVars",
      MathOp = MO_SUBTRACT } },
  } },
  -- The 1.0.0.150 release's own stub of this script sets NonDispellable = true; the 1.0.0.132 script has no such global.
  { Global = "NonDispellable", Value = true, New = true },
  -- The field is bound to and aimed at nothing on Riot's server (1.0.0.148 game, 26 of 26); the 132 script aims it at the cast's target, Viktor.
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "Viktor_Catalyst_green.troy" },
    Set = { TargetObjectVar = "Nothing" } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "Viktor_Catalyst_Fullmachine_green.troy" },
    Set = { TargetObjectVar = "Nothing" } },
  { Global = "OnBuffActivateBuildingBlocks", Function = "BBSpellEffectCreate", Where = { EffectName = "Viktor_Catalyst_Prototype_green.troy" },
    Set = { TargetObjectVar = "Nothing" } },
}
