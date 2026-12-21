-- Lulu, Pix, Faerie Companion: on Lulu (see CharScriptLulu.lua). NOT RETAIL: written for Amberline.
-- While Pix is with her, each attack she launches makes Pix fire its three bolts at the target (LuluFaerieMultishot).
-- Pix shows the attack: as Lulu's attack begins Pix turns to the target and plays Attack1, and when she begins Glitterlance Pix plays
-- Attack1 (Riot's 1.0.0.150/151 replays: a FaceDirection 0x4D and a PlayAnimation 0xAD "Attack1" on Pix in the frame of her 0x1A on
-- 740 of 1 082 attacks, the PlayAnimation alone at 226 of 226 LuluQ casts; flags 0). Riot also sent "Attack2" on 136 attacks: the
-- LuluFaerie file gives both names the same clip, so only Attack1 is played here. The attacks without it are not told apart in the
-- replays (Pix away, or a target it does not shoot): here Pix shows the attack when it will shoot.
-- When Lulu dies Pix plays Death, looping (Riot's 1.0.0.151 replays: a PlayAnimation 0xAD "Death" on Pix, flags 1, in the frame of
-- Lulu's death at 6 of 6 deaths). The time of Pix's Attack1 is kept (CharVars PixAttackAt) for LuluRobotBuddyPassive. Pix copies her emotes too (ProductionGameplayDispatcher.PlayEmote: Riot's own server, no script).
BuffOnDeathBuildingBlocks = {
  { Function = BBSetVarInTable, Params = { DestVar = "Pix", SrcVar = "Pix", SrcVarTable = "CharVars" } },
  { Function = BBPlayAnimation, Params = { AnimationName = "Death", ScaleTime = 0, TargetVar = "Pix", Loop = true, Blend = true, Lock = false } },
}
BuffOnPreAttackBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "PixAway", Src1VarTable = "CharVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Owner", Src2Var = "Target", CompareOp = CO_DIFFERENT_TEAM }, SubBlocks = {
        { Function = BBSetVarInTable, Params = { DestVar = "Pix", SrcVar = "Pix", SrcVarTable = "CharVars" } },
        { Function = BBGetUnitPosition, Params = { UnitVar = "Target", PositionVar = "TargetPos" } },
        { Function = BBFaceDirection, Params = { TargetVar = "Pix", LocationVar = "TargetPos" } },
        { Function = BBPlayAnimation, Params = { AnimationName = "Attack1", ScaleTime = 0, TargetVar = "Pix", Loop = false, Blend = true, Lock = false } },
        { Function = BBGetGameTime, Params = { SecondsVar = "PixAttackAt", SecondsVarTable = "CharVars" } },
      } },
    } },
  } },
}
BuffOnSpellCastBuildingBlocks = {
  { Function = BBGetCastInfo, Params = { DestVar = "SpellName", Info = GetSpellName } },
  { Function = BBIf, Params = { Src1Var = "SpellName", Value2 = "luluq", CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBSetVarInTable, Params = { DestVar = "Pix", SrcVar = "Pix", SrcVarTable = "CharVars" } },
    { Function = BBPlayAnimation, Params = { AnimationName = "Attack1", ScaleTime = 0, TargetVar = "Pix", Loop = false, Blend = true, Lock = false } },
    { Function = BBGetGameTime, Params = { SecondsVar = "PixAttackAt", SecondsVarTable = "CharVars" } },
  } },
}
BuffOnLaunchAttackBuildingBlocks = {
  { Function = BBIf, Params = { Src1Var = "PixAway", Src1VarTable = "CharVars", Value2 = 0, CompareOp = CO_EQUAL }, SubBlocks = {
    { Function = BBIf, Params = { Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET }, SubBlocks = {
      { Function = BBIf, Params = { Src1Var = "Owner", Src2Var = "Target", CompareOp = CO_DIFFERENT_TEAM }, SubBlocks = {
        { Function = BBSpellBuffAdd, Params = { TargetVar = "Target", AttackerVar = "Owner", BuffName = "LuluFaerieMultishot",
            BuffAddType = BUFF_REPLACE_EXISTING, StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1,
            Duration = 0.5, BuffVarsTable = "NextBuffVars", TickRate = 0.1, CanMitigateDuration = false, IsHiddenOnClient = true } },
      } },
    } },
  } },
}
-- Pix's tooltip ("dealing @f1@ magic damage total"): Riot's 1.0.0.150 replays send @f1@ = 15 + 9 x (L - 1 - floor(L / 4)) for Lulu's level L
-- (15, 24, 33, 33, 42, 51 from level 1 to 6; the 1.0.0.151 replays have 12 as the base) and @f2@ = 3 + 3 x floor(L / 2). The damage itself is
-- LuluPassiveMissile's (15 + 9 per two levels, from the wiki of 08/10/2012), which grows slower than this tooltip: see the note there.
BuffOnUpdateActionsBuildingBlocks = {
  { Function = BBGetLevel, Params = { TargetVar = "Owner", DestVar = "HeroLevel" } },
  { Function = BBMath, Params = { Src1Var = "HeroLevel", Src1Value = 0, Src2Value = 4, MathOp = MO_DIVIDE, DestVar = "Quarter" } },
  { Function = BBMath, Params = { Src1Var = "Quarter", Src1Value = 0, Src2Value = 0, MathOp = MO_ROUNDDOWN, DestVar = "Quarter" } },
  { Function = BBMath, Params = { Src1Var = "HeroLevel", Src1Value = 0, Src2Value = 1, MathOp = MO_SUBTRACT, DestVar = "Steps" } },
  { Function = BBMath, Params = { Src1Var = "Steps", Src2Var = "Quarter", Src1Value = 0, Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Steps" } },
  { Function = BBMath, Params = { Src1Var = "Steps", Src1Value = 0, Src2Value = 9, MathOp = MO_MULTIPLY, DestVar = "PixTotal" } },
  { Function = BBMath, Params = { Src1Var = "PixTotal", Src1Value = 0, Src2Value = 15, MathOp = MO_ADD, DestVar = "PixTotal" } },
  { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "PixTotal", Index = 1 } },
  { Function = BBMath, Params = { Src1Var = "HeroLevel", Src1Value = 0, Src2Value = 2, MathOp = MO_DIVIDE, DestVar = "Half" } },
  { Function = BBMath, Params = { Src1Var = "Half", Src1Value = 0, Src2Value = 0, MathOp = MO_ROUNDDOWN, DestVar = "Half" } },
  { Function = BBMath, Params = { Src1Var = "Half", Src1Value = 0, Src2Value = 3, MathOp = MO_MULTIPLY, DestVar = "PixTotal2" } },
  { Function = BBMath, Params = { Src1Var = "PixTotal2", Src1Value = 0, Src2Value = 3, MathOp = MO_ADD, DestVar = "PixTotal2" } },
  { Function = BBSetBuffToolTipVar, Params = { Value = 0, ValueVar = "PixTotal2", Index = 2 } },
}
