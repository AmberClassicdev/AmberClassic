-- NOT RETAIL. Power Chord (Song of Celerity, Tempo), 1.0.0.150 (Sona's passive). Written for 150 in place of the 1.0.0.132 file: Power
-- Chord's bonus magic damage is 8 + 10 x Sona's level (the 1.0.0.134 notes: "14 + (9 x level)" to "(10 x level)"; 1.0.0.136: "8 + (10 x
-- level)"; the 150 passive tooltip shows the amount as @f1@ with no number in its text). As in 1.0.0.132 the hit deals Sona's attack
-- damage, and SonaSongPCDeathRecapFix deals the bonus as magic damage so the death recap names Power Chord. The target (not a turret) is
-- slowed by 40% for 2 s, as in 1.0.0.132.
-- The chord's impact, SonaPowerChord_SongofSelerity_tar.troy: the record's hit effect is off in 150 (HaveHitEffect 0) and the 150 stub preloads it; Riot's 1.0.0.151 traffic
-- sends it on the unit hit (20 times in 150/replays/151, bound to the unit, target 0).
TargetExecuteBuildingBlocks = {
  {Function = BBSpellEffectCreate, Params = {BindObjectVar = "Target", EffectName = "SonaPowerChord_SongofSelerity_tar.troy", Flags = 0, EffectIDVar = "ChordHitFx", SpecificTeamOnly = TEAM_UNKNOWN, UseSpecificUnit = false, FOWTeam = TEAM_UNKNOWN, FOWVisibilityRadius = 0, SendIfOnScreenOrDiscard = false}},
  {Function = BBGetLevel, Params = {TargetVar = "Owner", DestVar = "Level"}},
  {Function = BBMath, Params = {Src1Var = "Level", Src1Value = 0, Src2Value = 10, DestVar = "TotalDamage", MathOp = MO_MULTIPLY}},
  {Function = BBMath, Params = {Src1Var = "TotalDamage", Src1Value = 0, Src2Value = 8, DestVar = "TotalDamage", DestVarTable = "NextBuffVars", MathOp = MO_ADD}},
  {Function = BBGetTotalAttackDamage, Params = {TargetVar = "Owner", DestVar = "AttackDamage"}},
  {Function = BBApplyDamage, Params = {AttackerVar = "Owner", CallForHelpAttackerVar = "Attacker", TargetVar = "Target", Damage = 0,
    DamageVar = "AttackDamage", DamageType = PHYSICAL_DAMAGE, SourceDamageType = DAMAGESOURCE_ATTACK, PercentOfAttack = 1, SpellDamageRatio = 0,
    PhysicalDamageRatio = 0, IgnoreDamageIncreaseMods = false, IgnoreDamageCrit = false}},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Attacker", AttackerVar = "Attacker", BuffName = "IfHasBuffCheck", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 0.25, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  {Function = BBIf, Params = {Src1Var = "Target", CompareOp = CO_IS_TYPE_AI}, SubBlocks = {
    {Function = BBIf, Params = {Src1Var = "Target", CompareOp = CO_IS_NOT_TURRET}, SubBlocks = {
      {Function = BBBreakSpellShields, Params = {TargetVar = "Target"}},
      {Function = BBSetVarInTable, Params = {DestVar = "MoveSpeedMod", DestVarTable = "NextBuffVars", SrcValue = -0.4}},
      {Function = BBSpellBuffAdd, Params = {TargetVar = "Target", AttackerVar = "Owner", BuffName = "Slow", BuffAddType = BUFF_STACKS_AND_OVERLAPS,
        StacksExclusive = true, BuffType = BUFF_Slow, MaxStack = 1, NumberOfStacks = 1, Duration = 2, BuffVarsTable = "NextBuffVars",
        TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
    }},
  }},
  {Function = BBSpellBuffAdd, Params = {TargetVar = "Target", AttackerVar = "Attacker", BuffName = "SonaSongPCDeathRecapFix", BuffAddType = BUFF_REPLACE_EXISTING,
    StacksExclusive = true, BuffType = BUFF_Internal, MaxStack = 1, NumberOfStacks = 1, Duration = 1, BuffVarsTable = "NextBuffVars",
    TickRate = 0, CanMitigateDuration = false, IsHiddenOnClient = false}},
  {Function = BBSpellBuffRemove, Params = {TargetVar = "Owner", AttackerVar = "Owner", BuffName = "SonaPowerChord", ResetDuration = 0}},
}
