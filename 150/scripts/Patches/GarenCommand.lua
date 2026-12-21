-- NOT RETAIL. GarenCommand, Courage (W) (1.0.0.132 script) with the 1.0.0.145 rework (patch notes 1.0.0.145, riftpatchnotes.com; the 150
-- tooltip): while the shield lasts (2/3/4/5/6 s, a BbScriptOverridesLine row) Garen takes 30% less damage (row) and has "30% Crowd Control
-- Reduction". The 132 script has no crowd control reduction; this patch adds a BuffOnAllowAdd hook that shortens an enemy's crowd control
-- by 30%, the way the shipped tenacity buffs do (Hardening, BurningAgony: Duration times the kept share, for the types Hardening lists).
-- garen_command_cas.troy plays to its end: Riot's server never killed it (53 creates in the 1.0.0.150/151 replays); the script keeps its id in
-- the cast's variables and removes the buff's, which hold none.
local Cut = { Function = BBMath, Params = { Src1Var = "Duration", Src1Value = 0, Src2Value = 0.7, DestVar = "Duration", MathOp = MO_MULTIPLY } }
Patches = {
  { Global = "OnBuffDeactivateBuildingBlocks", Function = "BBSpellEffectRemove", Where = { EffectIDVar = "Particle" }, Blocks = {} },
  { Global = "BuffOnAllowAddBuildingBlocks", Append = {
    { Function = BBIf, Params = { Src1Var = "Owner", Src2Var = "Attacker", CompareOp = CO_DIFFERENT_TEAM }, SubBlocks = {
        { Function = BBIf, Params = { Src1Var = "Type", Value2 = BUFF_Snare, CompareOp = CO_EQUAL }, SubBlocks = { Cut } },
        { Function = BBIf, Params = { Src1Var = "Type", Value2 = BUFF_Slow, CompareOp = CO_EQUAL }, SubBlocks = { Cut } },
        { Function = BBIf, Params = { Src1Var = "Type", Value2 = BUFF_Fear, CompareOp = CO_EQUAL }, SubBlocks = { Cut } },
        { Function = BBIf, Params = { Src1Var = "Type", Value2 = BUFF_Net, CompareOp = CO_EQUAL }, SubBlocks = { Cut } },
        { Function = BBIf, Params = { Src1Var = "Type", Value2 = BUFF_Sleep, CompareOp = CO_EQUAL }, SubBlocks = { Cut } },
        { Function = BBIf, Params = { Src1Var = "Type", Value2 = BUFF_Stun, CompareOp = CO_EQUAL }, SubBlocks = { Cut } },
        { Function = BBIf, Params = { Src1Var = "Type", Value2 = BUFF_Taunt, CompareOp = CO_EQUAL }, SubBlocks = { Cut } },
        { Function = BBIf, Params = { Src1Var = "Type", Value2 = BUFF_Silence, CompareOp = CO_EQUAL }, SubBlocks = { Cut } },
        { Function = BBIf, Params = { Src1Var = "Type", Value2 = BUFF_Blind, CompareOp = CO_EQUAL }, SubBlocks = { Cut } },
    } },
  } },
}
