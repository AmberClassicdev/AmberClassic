-- NOT RETAIL: written by hand for 1.0.0.150 (the 150 client ships this script with its PreLoad only).
-- Spirit of Dread on an enemy minion or monster (champions carry HecarimDefileLifeLeech, with its Hecarim_W_debuff.troy): Riot's server
-- put this buff, which the 150 stub preloads with no particle, on every drained unit that is not a champion (1.0.0.151 spectator
-- replays: 230 W casts; Hecarim_W_debuff only as often as HecarimDefileLifeLeech).
-- Hecarim (the buff's attacker) heals CharVars.HealShare of the damage this unit takes; from minions at most
-- CharVars.MinionCap over the cast.
BuffOnTakeDamageBuildingBlocks = {
  { Function = BBSetBuffCasterUnit, Params = { CasterVar = "Hecarim" } },
  { Function = BBIf, Params = { Src1Var = "Hecarim", CompareOp = CO_IS_NOT_DEAD }, SubBlocks = {
    { Function = BBMath, Params = { Src1Var = "DamageAmount", Src1Value = 0, Src2Var = "HealShare", Src2VarTable = "CharVars", Src2Value = 0, MathOp = MO_MULTIPLY, DestVar = "Heal" } },
    { Function = BBIf, Params = { Src1Var = "Owner", CompareOp = CO_IS_NOT_HERO }, SubBlocks = {
      { Function = BBMath, Params = { Src1Var = "MinionCap", Src1VarTable = "CharVars", Src1Value = 0, Src2Var = "MinionHealed", Src2VarTable = "CharVars", Src2Value = 0, MathOp = MO_SUBTRACT, DestVar = "Room" } },
      { Function = BBMath, Params = { Src1Var = "Room", Src1Value = 0, Src2Value = 0, MathOp = MO_MAX, DestVar = "Room" } },
      { Function = BBMath, Params = { Src1Var = "Heal", Src1Value = 0, Src2Var = "Room", Src2Value = 0, MathOp = MO_MIN, DestVar = "Heal" } },
      { Function = BBMath, Params = { Src1Var = "MinionHealed", Src1VarTable = "CharVars", Src1Value = 0, Src2Var = "Heal", Src2Value = 0, MathOp = MO_ADD, DestVarTable = "CharVars", DestVar = "MinionHealed" } },
    } },
    { Function = BBIf, Params = { Src1Var = "Heal", Value2 = 0, CompareOp = CO_GREATER_THAN }, SubBlocks = {
      { Function = BBIncHealth, Params = { TargetVar = "Hecarim", HealerVar = "Hecarim", Delta = 0, DeltaVar = "Heal" } },
    } },
  } },
}
